"""
ACCESO A BASES DE DATOS (Python + Microsoft SQL Server).

Este módulo concentra toda la conexión a la base de datos. El cliente C# nunca
toca la BD directamente: siempre pasa por el web service REST, y es este módulo
el que ejecuta el SQL contra SQL Server.

CONFIGURACIÓN: ajusta aquí abajo SERVIDOR / BASE_DATOS y el tipo de autenticación.

HILOS + SINCRONIZACIÓN:
El servidor REST (Flask) atiende varias peticiones en paralelo (varios hilos).
El proceso importante que NO se puede correr a la vez es "vender": si dos cajas
venden el mismo producto al mismo tiempo, el stock podría quedar mal.
Por eso se protege con un candado (threading.Lock) alrededor de la sección crítica.
"""

import threading
from datetime import datetime

import pyodbc

# ----------------------------------------------------------------------
# Configuración de la conexión 
# ----------------------------------------------------------------------
SERVIDOR = "localhost"          # instancia por defecto. Ej: r".\SQLEXPRESS" o "localhost\SQLEXPRESS"
BASE_DATOS = "TiendaCliente"    # el script la crea sola si no existe
DRIVER = "ODBC Driver 17 for SQL Server"

# Autenticación de Windows.
TRUSTED_CONNECTION = "yes"
USUARIO_SQL = ""                # solo si usas autenticación de SQL Server
PASSWORD_SQL = ""               # solo si usas autenticación de SQL Server

# Técnica de sincronización: un único candado global para la sección crítica de venta.
candado = threading.Lock()


def _cadena_conexion(base):
    """Arma la cadena de conexión ODBC. Si defines usuario/contraseña usa modo SQL Server."""
    partes = [f"DRIVER={{{DRIVER}}}", f"SERVER={SERVIDOR}", f"DATABASE={base}"]
    if USUARIO_SQL:
        partes += [f"UID={USUARIO_SQL}", f"PWD={PASSWORD_SQL}"]
    else:
        partes += [f"Trusted_Connection={TRUSTED_CONNECTION}"]
    partes.append("TrustServerCertificate=yes")
    return ";".join(partes)


def conectar(base=None):
    """Devuelve una conexión NUEVA a SQL Server (sin autocommit: hay que confirmar)."""
    return pyodbc.connect(_cadena_conexion(base or BASE_DATOS), autocommit=False)


def filas(cur):
    """Convierte el resultado de un cursor en una lista de diccionarios (para regresar JSON)."""
    columnas = [c[0] for c in cur.description]
    return [dict(zip(columnas, fila)) for fila in cur.fetchall()]


def inicializar():
    """Crea la base y las tablas si no existen, y carga datos de prueba la primera vez."""
    _asegurar_base()
    con = conectar()
    try:
        cur = con.cursor()
        for sentencia in _TABLAS:
            cur.execute(sentencia)
        con.commit()
        _sembrar_datos(con)
    finally:
        con.close()


def _asegurar_base():
    """Se conecta a 'master' y crea la base de datos si aún no existe."""
    con = pyodbc.connect(_cadena_conexion("master"), autocommit=True)
    try:
        con.cursor().execute(
            f"IF DB_ID(N'{BASE_DATOS}') IS NULL CREATE DATABASE [{BASE_DATOS}]"
        )
    finally:
        con.close()


def _sembrar_datos(con):
    """Inserta datos de ejemplo solo si las tablas están vacías."""
    cur = con.cursor()

    cur.execute("SELECT COUNT(*) FROM usuarios")
    if cur.fetchone()[0] == 0:
        cur.executemany(
            "INSERT INTO usuarios (usuario, password, rol) VALUES (?, ?, ?)",
            [("admin", "admin123", "admin"), ("cajero", "cajero123", "cajero")],
        )

    cur.execute("SELECT COUNT(*) FROM productos")
    if cur.fetchone()[0] == 0:
        cur.executemany(
            "INSERT INTO productos (nombre, precio, stock, stock_minimo) VALUES (?, ?, ?, ?)",
            [
                ("Coca-Cola 600 ml", 18.50, 40, 10),
                ("Sabritas Original", 17.00, 30, 8),
                ("Gansito", 22.00, 25, 6),
                ("Agua natural 1 L", 12.00, 50, 10),
                ("Galletas Emperador", 16.50, 9, 10),
            ],
        )

    cur.execute("SELECT COUNT(*) FROM clientes")
    if cur.fetchone()[0] == 0:
        cur.executemany(
            "INSERT INTO clientes (nombre, telefono, email) VALUES (?, ?, ?)",
            [
                ("Juan Pérez", "555-1234", "juan@correo.com"),
                ("María López", "555-9876", "maria@correo.com"),
                ("Público general", "-", "-"),
            ],
        )

    con.commit()


# Sentencias T-SQL para crear las tablas (IF OBJECT_ID ... evita el error si ya existen).
_TABLAS = [
    """
    IF OBJECT_ID('dbo.usuarios', 'U') IS NULL
    CREATE TABLE dbo.usuarios (
        id       INT IDENTITY(1,1) PRIMARY KEY,
        usuario  NVARCHAR(50)  NOT NULL UNIQUE,
        password NVARCHAR(100) NOT NULL,
        rol      NVARCHAR(20)  NOT NULL
    )
    """,
    """
    IF OBJECT_ID('dbo.productos', 'U') IS NULL
    CREATE TABLE dbo.productos (
        id           INT IDENTITY(1,1) PRIMARY KEY,
        nombre       NVARCHAR(120) NOT NULL,
        precio       FLOAT         NOT NULL,
        stock        INT           NOT NULL,
        stock_minimo INT           NOT NULL
    )
    """,
    """
    IF OBJECT_ID('dbo.clientes', 'U') IS NULL
    CREATE TABLE dbo.clientes (
        id       INT IDENTITY(1,1) PRIMARY KEY,
        nombre   NVARCHAR(120) NOT NULL,
        telefono NVARCHAR(40)  NULL,
        email    NVARCHAR(120) NULL
    )
    """,
    """
    IF OBJECT_ID('dbo.ventas', 'U') IS NULL
    CREATE TABLE dbo.ventas (
        id          INT IDENTITY(1,1) PRIMARY KEY,
        cliente_id  INT           NOT NULL,
        producto_id INT           NOT NULL,
        cantidad    INT           NOT NULL,
        fecha       DATETIME2     NOT NULL,
        CONSTRAINT fk_ventas_cliente  FOREIGN KEY (cliente_id)  REFERENCES dbo.clientes(id),
        CONSTRAINT fk_ventas_producto FOREIGN KEY (producto_id) REFERENCES dbo.productos(id)
    )
    """,
]


if __name__ == "__main__":
    inicializar()
    print(f"Base de datos preparada en la instancia '{SERVIDOR}', base '{BASE_DATOS}'.")
