"""
ACCESO A BASES DE DATOS (Python + SQLite)."""


import os
import sqlite3
import threading

RUTA_BD = os.path.join(os.path.dirname(os.path.abspath(__file__)), "tienda.db")

# Técnica de sincronización: un único candado global para la sección crítica de venta.
candado = threading.Lock()


def conectar():
    """Devuelve una conexión NUEVA a la base de datos (acceso por nombre de columna)."""
    con = sqlite3.connect(RUTA_BD)
    con.row_factory = sqlite3.Row
    con.execute("PRAGMA foreign_keys = ON")
    return con


def inicializar():
    """Crea las tablas si no existen y carga datos de prueba la primera vez."""
    with conectar() as con:
        con.executescript(
            """
            CREATE TABLE IF NOT EXISTS usuarios (
                id       INTEGER PRIMARY KEY AUTOINCREMENT,
                usuario  TEXT NOT NULL UNIQUE,
                password TEXT NOT NULL,
                rol      TEXT NOT NULL            -- 'admin' o 'cajero'
            );

            CREATE TABLE IF NOT EXISTS productos (
                id           INTEGER PRIMARY KEY AUTOINCREMENT,
                nombre       TEXT NOT NULL,
                precio       REAL NOT NULL,
                stock        INTEGER NOT NULL,
                stock_minimo INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS clientes (
                id       INTEGER PRIMARY KEY AUTOINCREMENT,
                nombre   TEXT NOT NULL,
                telefono TEXT,
                email    TEXT
            );

            CREATE TABLE IF NOT EXISTS ventas (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                cliente_id  INTEGER NOT NULL,
                producto_id INTEGER NOT NULL,
                cantidad    INTEGER NOT NULL,
                fecha       TEXT NOT NULL,
                FOREIGN KEY (cliente_id)  REFERENCES clientes(id),
                FOREIGN KEY (producto_id) REFERENCES productos(id)
            );
            """
        )
    sembrar_datos()


def sembrar_datos():
    """Inserta datos de ejemplo solo si la base está vacía."""
    with conectar() as con:
        if con.execute("SELECT COUNT(*) AS n FROM usuarios").fetchone()["n"] == 0:
            con.executemany(
                "INSERT INTO usuarios (usuario, password, rol) VALUES (?, ?, ?)",
                [("admin", "admin123", "admin"), ("cajero", "cajero123", "cajero")],
            )
        if con.execute("SELECT COUNT(*) AS n FROM productos").fetchone()["n"] == 0:
            con.executemany(
                "INSERT INTO productos (nombre, precio, stock, stock_minimo) VALUES (?, ?, ?, ?)",
                [
                    ("Coca-Cola 600 ml", 18.50, 40, 10),
                    ("Sabritas Original", 17.00, 30, 8),
                    ("Gansito", 22.00, 25, 6),
                    ("Agua natural 1 L", 12.00, 50, 10),
                    ("Galletas Emperador", 16.50, 9, 10),
                ],
            )
        if con.execute("SELECT COUNT(*) AS n FROM clientes").fetchone()["n"] == 0:
            con.executemany(
                "INSERT INTO clientes (nombre, telefono, email) VALUES (?, ?, ?)",
                [
                    ("Juan Pérez", "555-1234", "juan@correo.com"),
                    ("María López", "555-9876", "maria@correo.com"),
                    ("Público general", "-", "-"),
                ],
            )


def filas_a_lista(filas):
    """Convierte filas de SQLite en una lista de diccionarios (para regresar JSON)."""
    return [dict(f) for f in filas]


if __name__ == "__main__":
    inicializar()
    print(f"Base de datos preparada en: {RUTA_BD}")
