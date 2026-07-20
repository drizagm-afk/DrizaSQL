[Home](../home.md#introduction)

# Modelado
En este capítulo iniciaremos con el **modelado** de nuestro Negocio.

## Modelado Básico

### Entidades
Este negocio requiere de tres entidades principales *Cliente*, *Pedido* y *Producto*.

```dzsql
Cliente

Pedido

Producto
```

### Atributos
Para cada `Cliente` se debe registrar su *Nombre*, *Apellido* y *Fecha de Nacimiento*.

```dzsql
Cliente
    Nombre
    Apellido
    FechaNacimiento: DATE
```

Para cada `Pedido` necesitamos la *Fecha* en que se *solicitó*.

```dzsql
Pedido
    FechaSolicitud: DATE
```

Para cada `Producto` necesitamos su *Nombre*, *Stock* y *Precio*.

```dzsql
Producto
    Nombre
    Stock: NUMBER
    Precio: NUMBER
```

### Relaciones
Sabemos, a partir de las reglas del negocio, que la relación entre *Clientes* y *Pedidos* es del tipo **Uno a Muchos**:
- Un `Cliente` puede tener *muchos* `Pedidos`.
- Un `Pedido` le pertenece a un *único* `Cliente`.

```dzsql
Cliente -< Pedido
```

Aunque, un `Cliente` puede estar registrado y *no tener* `Pedidos`.

```dzsql
Cliente -< Pedido?
```

> Para establecer una *relación* entre dos *entidades*, dichas entidades deben haber sido definidas previamente.

También sabemos que la relación entre *Pedidos* y *Productos* es del tipo **Muchos a Muchos**, *Producto Pedido*:
- Un `Pedido` puede tener de *uno* a *muchos* `Productos`.
- Un `Producto` puede estar en *cero* o *muchos* `Pedidos`.

```dzsql
Pedido? >< Producto
```

Pero, también sabemos que, para cada *Producto Pedido* necesitamos almacenar su *Cantidad*.

```dzsql
Pedido? > ProductoPedido < Producto
    Cantidad: NUMBER
```

> Colocar un nombre entre una relación define su nombre `Pedido > ProductoPedido < Producto`. Como la relación `ProductoPedido` tiene *atributos*, también se lo considera como una *entidad*.

## Modelado Intermedio

### Restricciones de Atributos
#### NOTNULL
Cuando se registra un **`Cliente`**, su `Nombre` y `Apellido` no pueden estar *vacíos*, son datos obligatorios.

```dzsql
Cliente
    Nombre NOTNULL
    Apellido NOTNULL
    FechaNacimiento: DATE
```

Así mismo la `FechaSolicitud` de los **`Pedidos`**, y el `Nombre`, `Stock` y `Precio` de cada **`Producto`** también son *datos obligatorios*.

```dzsql
Pedido
    FechaSolicitud: DATE NOTNULL

Producto
    Nombre NOTNULL
    Stock: NUMBER NOTNULL
    Precio: NUMBER NOTNULL
```

#### UNIQUE
Aunque el `Nombre` no tan solo es obligatorio, sino también *único* en cada **`Producto`**.

```dzsql
Producto
    Nombre UNIQUE NOTNULL
    Stock: NUMBER NOTNULL
    Precio: NUMBER NOTNULL
```

### Valores por defecto
Cada vez que se registre un **`Pedido`**, de no registrarse una `FechaSolicitud`, se utilizará la *fecha actual* como *valor por defecto*.

```dzsql
Pedido
    FechaSolicitud: DATE NOTNULL DEFAULT(NOW)
```

El `Stock` del **`Producto`** también tiene un *valor por defecto*: cero.

```dzsql
Producto
    Nombre UNIQUE NOTNULL
    Stock: NUMBER NOTNULL DEFAULT(0)
    Precio: NUMBER NOTNULL
```

### Entidades ENUM
Cada `Pedido` tiene un *estado*, y este puede ser *En Espera*, *Entregado*, *Cancelado*.

```dzsql
Pedido
    FechaSolicitud: DATE NOTNULL DEFAULT(NOW)

EstadoPedido
    Nombre NOTNULL UNIQUE

Pedido >- EstadoPedido
```

En vez de insertar los valores de *En Espera*, *Entregado*, *Cancelado* manualmente en `EstadoPedido`, podemos usar `ENUM`, que sirve para crear una entidad con valores definidos.

```dzsql
EstadoPedido: ENUM
    EnEspera
    Entregado
    Cancelado
```

> Una Entidad `ENUM` solo posee el atributo `Nombre NOTNULL UNIQUE`, y sus valores no pueden tener espacios ni carácteres especiales.

### Herencia
El **Negocio** no tan solo mantiene registros de *Clientes*, sino también de *Empleados*. Para estos últimos se requiere registrar su *Nombre*, *Apellido* y *Fecha de Nacimiento* más el *Departamento del Negocio* en el que trabaja.

Para esto podemos usar herencia:

```dzsql
Persona
    Nombre NOTNULL
    Apellido NOTNULL
    FechaNacimiento: DATE

Persona.Cliente

Persona.Empleado
```

Aunque un `Empleado` también es un `Cliente`, por lo que podemos simplificar la relación.

```dzsql
Cliente
    Nombre NOTNULL
    Apellido NOTNULL
    FechaNacimiento: DATE

Cliente.Empleado
```

> `Cliente.Empleado` indica que *un `Empleado` es un `Cliente`*.

Finalmente añadimos la referencia al *Departamento* en que trabaja el `Empleado`.

```dzsql
Departamento: ENUM
    Recepcion
    Delivery
    Administracion

Empleado? >- Departamento
```

### Restricciones de Entidad (Multi-Atributo)
#### CHECK
El `Precio` y el `Stock` de cada `Producto` *siempre* tiene que ser *mayor a cero*, eso se tiene que validar de forma automática antes de registrar la data.

```dzsql
Producto
    Nombre UNIQUE NOTNULL
    Stock: NUMBER NOTNULL DEFAULT(0)
    Precio: NUMBER NOTNULL

ALTER Producto
    CHECK(Stock > 0)
    CHECK(Precio > 0)
```

> `ALTER` te permite añadir restricciones multi-atributo a una *entidad*, y se utiliza *después* de haber definido dicho *entidad*.

#### UNIQUE
Así mismo, el **Negocio** requiere que se registre un *Documento de Identidad* (DNI o Pasaporte) para cada `Cliente`, y que este *documento* debe ser *único*.

```dzsql
Cliente
    Nombre NOTNULL
    Apellido NOTNULL
    FechaNacimiento: DATE

Documento
    Numero

TipoDocumento: ENUM
    DNI
    Pasaporte

Documento? >- TipoDocumento

Cliente -- Documento
```

Escribir `Numero UNIQUE` no sería correcto, ya que:
- *Pasaporte con Numero 87654321*
- *DNI con Numero 87654321*

Son `Documentos` completamente diferentes. La condición de *unicidad* consiste en que no debe haber dos `Documentos` con `Numero` y `TipoDocumento` iguales.

```dzsql
Documento
    Numero

TipoDocumento: ENUM
    DNI
    Pasaporte

Documento? >- TipoDocumento

ALTER Documento
    UNIQUE(Numero, #TipoDocumento)
```

> `#TipoDocumento` hace referencia a el *ID único* de `TipoDocumento`. 

> Para utilizar un `#Entidad` en `ALTER` se debe definir previamente una relación entre la Entidad que se está alterando y la Entidad de la que quieres saber su *ID único*. Como `Documento? >- TipoDocumento`.

[DZSQL FILE (Modelado)](../TutorialFiles/model.dzsql)

---
*Siguiente [Tutorial: Queries](./query.md#queries)*