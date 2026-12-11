CONTRATO CON EL BACKEND 

REST  (http://127.0.0.1:5000/)
  POST   /login            {usuario, password}        -> {id, rol}  (401 si falla). rol: "admin" o "cajero"
  GET    /productos        -> [{id, nombre, precio, stock, stock_minimo}]
  POST   /productos        {nombre, precio, stock, stock_minimo}
  PUT    /productos/<id>   {nombre, precio, stock, stock_minimo}
  DELETE /productos/<id>
  GET    /clientes         -> [{id, nombre, telefono, email}]
  POST   /clientes         {nombre, telefono, email}
  PUT    /clientes/<id>    {nombre, telefono, email}
  DELETE /clientes/<id>
  POST   /vender           {cliente_id, producto_id, cantidad}   (400 con {"error": "..."} si no hay stock)

SOCKET (TCP 127.0.0.1:6000, texto, una línea por mensaje: TIPO|texto)
  El servidor reenvía cada línea a los demás clientes. Tipos: ALERTA, VENTA, CHAT.
  OJO: el cliente C# ya envía VENTA y ALERTA tras cada venta, así que el backend NO debe duplicarlas.
