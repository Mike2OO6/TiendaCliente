"""
SERVIDOR DE SOCKETS TCP (Python).

Escucha en 127.0.0.1:6000. Protocolo: una línea por mensaje con formato "TIPO|texto"
(ALERTA, VENTA, CHAT). Reenvía cada línea a TODOS los demás clientes conectados,
para que las alertas de stock y las ventas se vean en tiempo real en cada caja.

HILOS + SINCRONIZACIÓN:
Se crea un hilo por cada cliente conectado. La lista de clientes la tocan varios
hilos a la vez (el que acepta conexiones y los que reenvían), por eso se protege
con un candado (threading.Lock).

Ejecutar:  python servidor_socket.py   (solo usa la librería estándar)
"""

import socket
import threading

HOST = "127.0.0.1"
PUERTO = 6000

# Técnica de sincronización: protege la colección compartida de clientes.
candado = threading.Lock()
clientes = set()


def quitar_cliente(conn):
    with candado:
        clientes.discard(conn)
    try:
        conn.close()
    except OSError:
        pass


def reenviar_a_todos(origen, texto):
    """Manda el mensaje a todos los clientes menos al que lo envió."""
    datos = (texto + "\n").encode("utf-8")
    with candado:
        destinatarios = [c for c in clientes if c is not origen]
    for c in destinatarios:
        try:
            c.sendall(datos)
        except OSError:
            quitar_cliente(c)


def atender_cliente(conn, direccion):
    """Hilo dedicado a un cliente: lee lo que envía y lo reenvía a los demás."""
    with candado:
        clientes.add(conn)
    print(f"[socket] conectado {direccion}  (total: {len(clientes)})")

    buffer = b""
    try:
        while True:
            datos = conn.recv(4096)
            if not datos:
                break
            buffer += datos
            while b"\n" in buffer:
                linea, buffer = buffer.split(b"\n", 1)
                texto = linea.decode("utf-8", "replace").strip()
                if texto:
                    print(f"[socket] {direccion} -> {texto}")
                    reenviar_a_todos(conn, texto)
    except OSError:
        pass
    finally:
        quitar_cliente(conn)
        print(f"[socket] desconectado {direccion}")


def main():
    servidor = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    servidor.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    servidor.bind((HOST, PUERTO))
    servidor.listen()
    print(f"Servidor de sockets escuchando en {HOST}:{PUERTO}")

    try:
        while True:
            conn, direccion = servidor.accept()
            hilo = threading.Thread(target=atender_cliente, args=(conn, direccion), daemon=True)
            hilo.start()
    except KeyboardInterrupt:
        print("\n[socket] cerrando servidor...")
    finally:
        servidor.close()


if __name__ == "__main__":
    main()
