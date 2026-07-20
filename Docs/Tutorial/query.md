[Home](../home.md#introduction)

# Queries
Ya con nuestro *modelado* terminado y *data inicial* agregada, vamos a elaborar nuestras *consultas* o **queries**.

Así como con *insert*, para elaborar **queries** tenemos que habilitar un *plugin*. Para esto, colocaremos la siguiente *directriz* antes de iniciar las *consultas*.

```dzsql
$query:enable
```

## Queries Básicas
Necesitamos todos los `Productos`.

```dzsql
QUERY {
    FROM Producto
}
```

### Where
Necesitamos los `Productos` con `Stock` menor a 20.

```dzsql
QUERY {
    FROM Producto
    WHERE Stock < 20
}
```

Ahora los `Productos` con `Stock` entre 10 y 20.

```dzsql
QUERY {
    FROM Producto
    WHERE Stock IN 10..20
}
```

Finalmente los `Productos` con `Stock` igual a 10, 12 o 15.

```dzsql
QUERY {
    FROM Producto
    WHERE Stock IN [10, 12, 15]
}
```

### Order By
Necesitamos todos los `Productos` ordenados de menor a mayor `Precio`. *(Ascendente)*

```dzsql
QUERY {
    FROM Producto
    ORDER BY Precio
}
```

Ahora la misma lista, pero los `Productos` ordenados de mayor a menor `Precio`. *(Descendente)*

```dzsql
QUERY {
    FROM Producto
    ORDER BY Precio DESC
}
```

### Limit
Necesitamos los dos `Productos` más caros.

```dzsql
QUERY {
    FROM Producto
    ORDER BY Precio
    LIMIT 2
}
```

Ahora el tercer `Producto` más caro.

```dzsql
QUERY {
    FROM Producto
    ORDER BY Precio
    LIMIT 1 OFFSET 2
}
```

## Queries Intermedias

### Relaciones

#### JOIN
Necesitamos todos los `Pedidos` con `Estado Pedido` igual a *En Espera*. Recordemos que ambos están relacionados por `Pedido >- EstadoPedido`.

```dzsql
QUERY (p) {
    FROM Pedido p >> EstadoPedido ep
    WHERE ep IS EnEspera
}
```

> Los *JOINs* o *conexiones* en ***DzSQL*** están basadas en grafos, el operador `Inicio >> Fin` va a buscar el camino más corto para llegar de la entidad `Inicio` a la entidad `Fin`, si hay ambiguedades en la búsqueda de caminos, se deberá detallar más el *JOIN* usando entidades intermedias `Inicio >> Parada >> Fin` o el nombre explícito de una relación intermedia `Inicio >> InicioFin >> Fin`.

Necesitamos todos los `Pedidos` con estado *En Espera*, pero también el `Cliente` que hizo el `Pedido`.

```dzsql
QUERY (c, p) {
    FROM Pedido p >> EstadoPedido ep,
        p >> Cliente c
    WHERE ep IS EnEspera
}
```

> Usar `FROM ..., ...` permite abrir una nueva ramificación, esta ramificación debe iniciar usando un *alias de entidad* creado en un *JOIN* anterior.

#### LEFT JOIN
Necesitamos todos los `Clientes` y sus `Pedidos`, pero también debemos incluir a los `Clientes` que no tienen ningún `Pedido`.

```dzsql
QUERY (c, p) {
    FROM Cliente c >> Pedido? p
}
```

> En este caso la relación es `Pedido? >- Cliente`, por lo que puede o no haber `Pedidos`, por eso usamos el *LEFT JOIN*. Pero si intentamos conectar con un *LEFT JOIN* una entidad no opcional, arrojará un *error*.

> Todas las *conexiones* definidas después de un *LEFT JOIN*, se agrupan de forma automática como una ramificación *(solo cuando la siguiente conexión es un JOIN y no LEFT JOIN):*
> 
> La conexión `FROM Cliente c >> Pedido? p >> EstadoPedido ep` se convierte a `FROM Cliente c >> Pedido? p, p >> EstadoPedido ep`

### Herencia

#### JOIN
Necesitamos listar todos los `Empleados` con sus *nombres*.

```dzsql
QUERY (c.Nombre) {
    FROM Empleado e : Cliente c
}
```

> Si bien el operador normal de *conexiones* `>>` puede navegar por relaciones de *herencia*, es mejor utilizar el operador de *conexiones por herencia* de forma explícita `:`.

Aunque también podemos buscando todos los `Clientes` seleccionando únicamente los que son `Empleados`.

```dzsql
QUERY (Nombre) {
    FROM Cliente
    WHERE this IS Empleado
}
```

> De no crear ningún *alias de entidad*, se puede usar la palabra reservada `this` para hacer referencia a la entidad actual.

#### LEFT JOIN
Necesitamos todos los `Clientes` y sus `Departamentos` en caso de ser `Empleados`.

```dzsql
QUERY (c.Nombre, d.Nombre) {
    FROM Cliente c : Empleado? >> Departamento d
}
```

> Los *LEFT JOIN* por *herencia* tienen las mismas validaciones y agrupamiento automático que un *LEFT JOIN* normal.

### Relación o Herencia *INLINE*
En vez de realizar el *JOIN* dentro de la clausula *from* para luego referenciarlo fuera, podemos realizarlo directamente donde lo necesitamos. ***DzSQL*** lo incluirá dentro del grafo de conexiones automáticamente.

```dzsql
QUERY (c, p) {
    FROM Cliente c >> Pedido p
    WHERE (p >> EstadoPedido) IS EnEspera
}
```

> *Inline JOINs* incluyen tanto relaciones `>>` como herencias `:`, estos no pueden definir *aliases de entidad*.

> Si no hay ningún *alias de entidad* registrado, los *Inline JOINs* se pueden definir como `>> Entidad` o `this >> Entidad`.

### Modificadores de Query

#### UNIQUE
Necesitamos todos los `Clientes` que tiene al menos un `Pedido`, sin repetir ningún `Cliente`.

```dzsql
QUERY UNIQUE (c) {
    FROM Cliente c >> Pedido
}
```

#### FIRST
Necesitamos el `Producto` más barato.

```dzsql
QUERY FIRST {
    FROM Producto
    ORDER BY Precio
}
```

> El modificador `FIRST` se traduce como `ORDER BY ... LIMIT 1`.

#### LAST
Necesitamos el `Producto` más caro.

```dzsql
QUERY LAST {
    FROM Producto
    ORDER BY Precio
}
```

> El modificador `LAST` se traduce como `ORDER BY ... DESC LIMIT 1`.

### Subqueries
Necesitamos los `Productos` más caros que el *precio promedio* de todos los `Productos`.

```dzsql
QUERY {
    FROM Producto
    WHERE Precio > AVG(
        QUERY (Precio) FROM Producto
    )
}
```

### Unir Queries

#### UNION ALL
Necesitamos los nombres de todos los `Clientes` con `DNI`, más de los `Empleados` con `Pasaporte`.

```dzsql
QUERY {
    FROM [
        ...QUERY (c.Nombre) FROM Cliente c >> TipoDocumento d WHERE d IS DNI,
        ...QUERY (c.Nombre) FROM Empleado e >> TipoDocumento d WHERE d IS Pasaporte
    ]
}
```

> *UNIONs* pueden contener tanto listas deconstruidas *(subqueries, intervalos, otros UNIONs)* como valores literales *(textos, numeros, booleanos, fechas)*.

#### UNION (UNIQUE)
Necesitamos la misma lista anterior, pero evitando nombres duplicados.

```dzsql
QUERY {
    FROM UNIQUE[
        ...QUERY (c.Nombre) FROM Cliente c >> TipoDocumento d WHERE d IS DNI,
        ...QUERY (c.Nombre) FROM Empleado e >> TipoDocumento d WHERE d IS Pasaporte
    ]
}
```

> Para esta consulta específica también se podría haber usado el *modificador de query* `UNIQUE`.

### Expresiones

#### IS
Necesitamos los `Productos` cuyo *precio* sea mayor a 1, menor a 5, o este entre 7, 8 y 9.

Podemos elaborar esta *query*.

```dzsql
QUERY {
    FROM Producto
    WHERE (Precio > 1 && Precio < 5) || Precio IN [7, 8, 9]
}
```

Aunque también podemos usar la expresión `IS` para simplificar la condición.

```dzsql
QUERY {
    FROM Producto
    WHERE Precio IS (>1 AND <5) OR IN [7, 8, 9]
}
```

> El uso de `IS` es obligatorio para evaluaciones de *identidad* como *IDs `p IS idPersona`*, *Enums `Estado IS EnEspera`*, y *Herencia `Cliente IS Empleado`*.

#### IF-ELIF-ELSE
Necesitamos, junto a cada `Producto`, una categoría de *precio*:
- Barato si es menor a 2
- Medio si no es Barato y es menor a 5
- Caro si no es ninguna de las anteriores

```dzsql
QUERY (p, 
    IF (Precio < 2) "Barato"
    ELIF (Precio < 5) "Medio"
    ELSE "Caro"
) {
    FROM Producto
}
```

#### MATCH
En el ejemplo anterior, hemos usado una cadena de `IF-ELIF-ELSE`, pero como todas las validaciones son sobre un único atributo `Precio`, podemos simplificarlo con un `MATCH`.

```dzsql
QUERY (p, MATCH(Precio) {
    <2 THEN "Barato",
    <5 THEN "Medio",
    DEFAULT "Caro"
}) {
    FROM Producto
}
```

> Los *casos* de un *`MATCH`* funcionan de la misma forma que `IS`, por lo que se pueden utilizar todas sus capacidades.

## Queries Reusables
Necesitamos saber la cantidad de *reservas* por `Producto`. Cuando un `Pedido` está *En Espera*, se *reserva* su cantidad de *productos pedidos*.

```dzsql
QUERY (#p AS IdProducto, SUM(pp.Cantidad) AS Reserva) {
    FROM Producto p >> ProductoPedido pp >> EstadoPedido e
    WHERE e IS EnEspera
}
```

Esta *query* va a ser utilizada muchas veces, por queries de reportes y demás. Para evitar reescribirla varias veces podemos hacerla reutilizable.

```dzsql
QUERY ReservaPorProducto -> (#p AS IdProducto, SUM(pp.Cantidad) AS Reserva) {
    FROM Producto p >> ProductoPedido pp >> EstadoPedido e
    WHERE e IS EnEspera
}
```

Ahora simplemente la llamamos por su nombre cada vez que la necesitemos. Como por ejemplo, para listar el stock real de cada producto.

```dzsql
QUERY (#p, p.Stock - r.Reserva) {
    FROM Producto p >> ReservaPorProducto r
}
```

> Debido a que `ReservaPorProducto` cuenta con `#p` *(ID único de Producto)*, se puede hacer un *JOIN* con `Producto`.

### Query con Parámetros
Ya hemos creado `ReservaPorProducto`. Pero, muchas otras *queries* también requieren saber la *reserva* de un `Producto` exacto basado en su *nombre*. Para evitar hacer una *subquery* y una clausula *where* repetidamente, podemos crear una *query reutilizable* con *parámetros*.

```dzsql
QUERY ReservaPorNombreDeProducto(nombre: STRING) -> (#p AS IdProducto, SUM(pp.Cantidad) AS Reserva) {
    FROM Producto p >> ProductoPedido pp >> EstadoPedido e
    WHERE e IS EnEspera AND p.Nombre == nombre
}
```

También necesitamos hacer una *query reutilizable* para determinar la cantidad de `Productos` *reservados* por un `Cliente` o lista de *clientes* determinada.

```dzsql
QUERY ReservaPorCliente(c: Cliente[]) -> (#p AS IdProducto, SUM(pp.Cantidad) AS Reserva) {
    FROM c >> Pedido pe,
        pe >> ProductoPedido pp >> Producto p,
        pe >> EstadoPedido e
    WHERE e IS EnEspera
}
```

> Los parámetros de *queries reutilizables* también permiten pasar selecciones de otras *queries*.

### Records
Tenemos tres *queries* que devuelven la *reserva* de un `Producto`, y todas mantienen la misma estructura de *`(IdProducto, Reserva)`*. Si algún día quisieramos añadir más *queries* con la misma estructura, o cambiar el nombre de *IdProducto* a *Id*, tendriamos que hacerlo manualmente en cada *query*. Para evitar esto, podemos definir un `RECORD`.

```dzsql
RECORD ProdReserva
    IdProducto: #Producto
    Reserva: NUMBER
```

> El *Tipo* de parámetro `#Producto` hace referencia al *ID único* de la entidad `Producto`. Si bien se podría utilizar `NUMBER` y luego validar el *ID* `#p == r.IdProducto`, definir el *Tipo ID* exacto permite utilizar *JOINs* y evitar errores de uso.

Y utilizar este `RECORD` como valor de retorno en cada *query*.

```dzsql
QUERY ReservaPorProducto -> ProdReserva(#p, SUM(pp.Cantidad)) {
    FROM Producto p >> ProductoPedido pp >> EstadoPedido e
    WHERE e IS EnEspera
}

QUERY ReservaPorNombreDeProducto(nombre: STRING) -> ProdReserva(#p, SUM(pp.Cantidad)) {
    FROM Producto p >> ProductoPedido pp >> EstadoPedido e
    WHERE e IS EnEspera AND p.Nombre == nombre
}

QUERY ReservaPorCliente(c: Cliente[]) -> ProdReserva(#p, SUM(pp.Cantidad)) {
    FROM c >> Pedido pe,
        pe >> ProductoPedido pp >> Producto p,
        pe >> EstadoPedido e
    WHERE e IS EnEspera
}
```

## Queries Nativas
Las queries en ***DzSQL*** se enfocan en cubrir lo mínimo necesario para realizar aplicativos, si alguna vez necesitaras una *query* con *funciones especializadas* o *capacidades* que ***DzSQL*** no cubre, podemos usar `NATIVE QUERY`.

```dzsql
NATIVE QUERY {"
    ...
"}
```

En caso quisieramos usar esta `NATIVE QUERY` como una *query reutilizable*, tendremos que especificar su valor de retorno.

```dzsql
NATIVE QUERY ReservaCompleja -> (IdProducto: #Producto, Reserva: NUMBER) {"
    ...
"}
```

O utilizar un `RECORD`

```dzsql
NATIVE QUERY ReservaCompleja -> ProdReserva {"
    ...
"}
```

> Las *queries nativas* también permiten el uso de *parámetros*, sus valores se insertan entre llaves `{param}`.

### Queries Nativas Importadas
Así mismo, es posible requerir *vistas nativas* de un dialecto de *SQL* específico. Para poder usarlas en ***DzSQL*** *queries* solo tendremos que especificar su nombre y valor de retorno.

```dzsql
NATIVE QUERY USER_TABLES -> (TABLE_NAME: STRING, TABLESPACE_NAME: STRING, STATUS: STRING)
```

## Funciones Nativas

### Funciones Nativas Importadas
De la misma forma, las *funciones* en ***DzSQL***, solo se enfocan en cubrir lo indispensable. Para poder usar *funciones nativas* de un dialecto de *SQL* específico debemos especificar su nombre, parámetros y valor de retorno.

```dzsql
$query:native
NATIVE FUNC NVL(expr1: STRING, expr2: STRING) -> STRING
```

[DZSQL FILE (Queries)](../TutorialFiles/query.dzsql)

---
*Siguiente [Tutorial: Generadores](./generators.md#generadores)* 