"""
WEB SERVICE REST (Python + Flask) para acceso a la base de datos.

Expone operaciones CRUD (Crear, Leer, Actualizar, Borrar) sobre productos y
clientes, además del login y la operación de venta. El cliente C# consume este
servicio por HTTP en http://127.0.0.1:5000/  (ver README.txt del proyecto).

Ejecutar:  python servidor_rest.py
Requiere:  pip install flask
"""

from datetime import datetime

from flask import Flask, jsonify, request

import base_datos

app = Flask(__name__)


def cuerpo():
    """Lee el JSON que mandó el cliente (si no viene, devuelve diccionario vacío)."""
    return request.get_json(silent=True) or {}


# -----------------------------------------------------------------------
# LOGIN
# -----------------------------------------------------------------------
@app.post("/login")
def login():
    datos = cuerpo()
    con = base_datos.conectar()
    try:
        fila = con.execute(
            "SELECT id, rol FROM usuarios WHERE usuario = ? AND password = ?",
            (datos.get("usuario"), datos.get("password")),
        ).fetchone()
    finally:
        con.close()

    if fila is None:
        return jsonify({"error": "Usuario o contraseña incorrectos"}), 401
    return jsonify({"id": fila["id"], "rol": fila["rol"]})


# -----------------------------------------------------------------------
# PRODUCTOS  (CRUD)
# -----------------------------------------------------------------------
@app.get("/productos")
def listar_productos():
    con = base_datos.conectar()
    try:
        filas = con.execute(
            "SELECT id, nombre, precio, stock, stock_minimo FROM productos ORDER BY id"
        ).fetchall()
    finally:
        con.close()
    return jsonify(base_datos.filas_a_lista(filas))


@app.post("/productos")
def crear_producto():
    d = cuerpo()
    con = base_datos.conectar()
    try:
        cur = con.execute(
            "INSERT INTO productos (nombre, precio, stock, stock_minimo) VALUES (?, ?, ?, ?)",
            (d["nombre"], float(d["precio"]), int(d["stock"]), int(d["stock_minimo"])),
        )
        con.commit()
        return jsonify({"id": cur.lastrowid}), 201
    finally:
        con.close()


@app.put("/productos/<int:pid>")
def actualizar_producto(pid):
    d = cuerpo()
    con = base_datos.conectar()
    try:
        con.execute(
            "UPDATE productos SET nombre = ?, precio = ?, stock = ?, stock_minimo = ? WHERE id = ?",
            (d["nombre"], float(d["precio"]), int(d["stock"]), int(d["stock_minimo"]), pid),
        )
        con.commit()
    finally:
        con.close()
    return jsonify({"ok": True})


@app.delete("/productos/<int:pid>")
def eliminar_producto(pid):
    con = base_datos.conectar()
    try:
        con.execute("DELETE FROM productos WHERE id = ?", (pid,))
        con.commit()
    finally:
        con.close()
    return jsonify({"ok": True})


# -----------------------------------------------------------------------
# CLIENTES  (CRUD)
# -----------------------------------------------------------------------
@app.get("/clientes")
def listar_clientes():
    con = base_datos.conectar()
    try:
        filas = con.execute(
            "SELECT id, nombre, telefono, email FROM clientes ORDER BY id"
        ).fetchall()
    finally:
        con.close()
    return jsonify(base_datos.filas_a_lista(filas))


@app.post("/clientes")
def crear_cliente():
    d = cuerpo()
    con = base_datos.conectar()
    try:
        cur = con.execute(
            "INSERT INTO clientes (nombre, telefono, email) VALUES (?, ?, ?)",
            (d["nombre"], d.get("telefono", ""), d.get("email", "")),
        )
        con.commit()
        return jsonify({"id": cur.lastrowid}), 201
    finally:
        con.close()


@app.put("/clientes/<int:cid>")
def actualizar_cliente(cid):
    d = cuerpo()
    con = base_datos.conectar()
    try:
        con.execute(
            "UPDATE clientes SET nombre = ?, telefono = ?, email = ? WHERE id = ?",
            (d["nombre"], d.get("telefono", ""), d.get("email", ""), cid),
        )
        con.commit()
    finally:
        con.close()
    return jsonify({"ok": True})


@app.delete("/clientes/<int:cid>")
def eliminar_cliente(cid):
    con = base_datos.conectar()
    try:
        con.execute("DELETE FROM clientes WHERE id = ?", (cid,))
        con.commit()
    finally:
        con.close()
    return jsonify({"ok": True})


# -----------------------------------------------------------------------
# VENDER  (proceso importante protegido con el candado)
# -----------------------------------------------------------------------
@app.post("/vender")
def vender():
    d = cuerpo()
    try:
        cliente_id = int(d["cliente_id"])
        producto_id = int(d["producto_id"])
        cantidad = int(d["cantidad"])
    except (KeyError, TypeError, ValueError):
        return jsonify({"error": "Datos de venta inválidos"}), 400

    if cantidad <= 0:
        return jsonify({"error": "La cantidad debe ser mayor a cero"}), 400

    # SECCIÓN CRÍTICA: solo un hilo a la vez puede revisar el stock y descontarlo.
    with base_datos.candado:
        con = base_datos.conectar()
        try:
            p = con.execute(
                "SELECT nombre, stock FROM productos WHERE id = ?", (producto_id,)
            ).fetchone()
            if p is None:
                return jsonify({"error": "El producto no existe"}), 404
            if p["stock"] < cantidad:
                return jsonify({"error": f"Stock insuficiente de {p['nombre']} (quedan {p['stock']})"}), 400

            con.execute("UPDATE productos SET stock = stock - ? WHERE id = ?", (cantidad, producto_id))
            con.execute(
                "INSERT INTO ventas (cliente_id, producto_id, cantidad, fecha) VALUES (?, ?, ?, ?)",
                (cliente_id, producto_id, cantidad, datetime.now().isoformat(timespec="seconds")),
            )
            con.commit()
            restante = p["stock"] - cantidad
        finally:
            con.close()

    return jsonify({"ok": True, "producto": p["nombre"], "restante": restante})


# -----------------------------------------------------------------------
# INICIO
# -----------------------------------------------------------------------
if __name__ == "__main__":
    base_datos.inicializar()   # crea tablas y datos de prueba
    print("Web service REST escuchando en http://127.0.0.1:5000/")
    app.run(host="127.0.0.1", port=5000, threaded=True)
