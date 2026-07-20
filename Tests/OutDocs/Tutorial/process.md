[Home](../home.md#introduction)

# Procesos
Con nuestro *modelado*, *data inicial* y *queries* terminadas, crearemos procesos para las reglas de negocio que *modifican* datos, los **procedimientos** y **triggers**.

Igualmente, estos requieren un *plugin* especial, el cual activaremos antes de iniciar.

```dzsql
$proc:enable
```

## Procedimientos
Un *procedimiento* agrupa lógica reutilizable con efectos secundarios *(`INSERT`, `UPDATE` y `DELETE`)*.

Estos se definen de forma muy similar a una función, se escriben a base de *sentencias* y poseen tanto *parámetros* como *valor de retorno* (este último es opcional).

> `INSERT` tiene la misma sintaxis que la vista en *Data Inicial*, excepto que para colocar valores se usan *llaves*.

```dzsql
INSERT Producto {
    ("Botella de Agua", 1) #ProdAgua,
    ("Caja de Jugo", 3) #ProdJugo,
    ("Paquete de Galletas", 2) #ProdGalleta
}
```

### UPDATE
Necesitamos reponer el `Stock` de un `Producto` específico luego de recibir inventario nuevo.

```dzsql
PROC ReponerStock(prod: #Producto, cantidad: NUMBER) {
    UPDATE Producto(Stock) WHERE this IS prod {
        (Stock + cantidad)
    }
}
```

> El *header* de `UPDATE` posee las mismas capacidades que el *header* de `INSERT`.

### DELETE
Necesitamos eliminar los `Pedidos` cancelados con más de un año de antigüedad.

```dzsql
PROC LimpiarPedidos() {
    DELETE Pedido WHERE (>> EstadoPedido) IS Cancelado AND FechaSolicitud < NOW - YEARS(1)
}
```

## Triggers
Los *triggers* son *procedimientos* que se activan al realizar una modificación en la base de datos, sea `INSERT`, `UPDATE` o `DELETE`.

Necesitamos que, *cada vez* que el *estado* de un `Pedido` sea cambiado a *Entregado*, el *stock* debe actualizarse con las cantidades de los *productos pedidos*.

```dzsql
$proc:trigger(Pedido, AFTER_UPDATE, EACH)
PROC DescontarStock(OLD, NEW) {
    IF (EXISTS QUERY (e IS Entregado) FROM OLD >> EstadoPedido e 
    || !EXISTS QUERY (e IS Entregado) FROM NEW >> EstadoPedido e) {
        RETURN
    },
    FOR (prod IN QUERY (#p as Id, pp.Cantidad) FROM NEW >> ProductoPedido pp >> Producto p) {
        ReponerStock(prod.Id, prod.Cantidad)
    }
}
```

> La directriz `$proc:trigger` te permite convertir un *procedimiento* en un *trigger*, definiendo su *entidad objetivo*, *evento* y si se aplica *por la modificación en su conjunto*, o *por cada fila de la modificación*.

[DZSQL FILE (Procesos)](../TutorialFiles/process.dzsql)

---
*Siguiente [Tutorial: Generadores](./generators.md#generadores)*