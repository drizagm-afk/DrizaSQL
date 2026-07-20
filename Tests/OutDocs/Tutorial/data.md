[Home](../home.md#introduction)

# Data Inicial
Con el *modelado* ya terminado, empezaremos a **insertar** data en nuestro sistema para luego hacer pruebas con *queries*.

Antes de iniciar debemos habilitar el *plugin* de insertado de data ***persist*** (a diferencia del plugin para modelado ***model***, que está habilitado por defecto). Para esto, colocaremos esta *directriz* antes de insertar la data.

```dzsql
$persist:enable
```

## Insert

### Insert Básico
Vamos a registrar una lista de *productos* para el **Negocio**. Recordemos los atributos requeridos por `Producto`:

```dzsql
Producto
    Nombre UNIQUE NOTNULL
    Stock: NUMBER NOTNULL DEFAULT(0)
    Precio: NUMBER NOTNULL
```

Registraremos la siguiente lista de productos:
- Botella de Agua ($1)
- Caja de Jugo ($3)
- Paquete de Galletas ($2)

Todos tienen un Stock de *cero*.

Mantendremos una referencia a ellos ya que los utilizaremos luego para los *pedidos*

```dzsql
INSERT Producto(Nombre, Stock, Precio)
    ("Botella de Agua", 0, 1) #ProdAgua
    ("Caja de Jugo", 0, 3) #ProdJugo
    ("Paquete de Galletas", 0, 2) #ProdGalleta
```

> Usar `#AliasFila` al final de la fila insertada, mantiene una referencia reutilizable a dicha fila. Los *aliases de fila* solo pueden ser utilizados dentro de la misma *sección* *(a menos que la fila insertada posea algún valor `UNIQUE`)* y deben ser únicos.

Aunque, debido a que `Stock` tiene un *valor por defecto* de *cero*, podemos evitar escribir de nuevo el valor.

```dzsql
INSERT Producto(Nombre, Stock, Precio)
    ("Botella de Agua", _, 1) #ProdAgua
    ("Caja de Jugo", _, 3) #ProdJugo
    ("Paquete de Galletas", _, 2) #ProdGalleta
```

Así mismo, debido a que todos los `Stock` son el *valor por defecto*, podemos omitir completamente dicho *atributo*.

```dzsql
INSERT Producto(Nombre, Precio)
    ("Botella de Agua", 1) #ProdAgua
    ("Caja de Jugo", 3) #ProdJugo
    ("Paquete de Galletas", 2) #ProdGalleta
```

### Insert con Relación (Manual)
Vamos a registrar una lista de *clientes*. Recordemos sus atributos requeridos:

```dzsql
Cliente
    Nombre NOTNULL
    Apellido NOTNULL
    FechaNacimiento: DATE

TipoDocumento: ENUM
    DNI
    Pasaporte

Documento
    Numero

Documento? >- TipoDocumento
Cliente -- Documento
```

Registraremos la siguiente lista de clientes:
- Martín Guzmán 10/12/1998 (DNI 71198745)
- Juan Pérez 08/02/2004 (DNI 89723456)
- Pedro Suárez 21/09/2001 (Pasaporte 12345678)

Mantendremos una referencia a ellos ya que los utilizaremos luego para los *pedidos*

Un `Cliente` requiere un *Documento de Identidad*, por lo que iniciaremos registrando los `Documentos`.

```dzsql
INSERT Documento(Numero, #TipoDocumento)
    (71198745, DNI) #DocMartin
    (89723456, DNI) #DocJuan
    (12345678, Pasaporte) #DocPedro
```

> `TipoDocumento` es una Entidad `ENUM`, por lo que podemos escribir directamente sus valores.

Ahora, registraremos los `Clientes` con sus respectivos `Documentos`, utilizando los *aliases de fila* que definimos.

```dzsql
INSERT Cliente(Nombre, Apellido, FechaNacimiento, #Documento)
    ("Martín", "Guzmán", /1998-12-10/, DocMartin) #Martin
    ("Juan", "Pérez", /2004-02-08/, DocJuan) #Juan
    ("Pedro", "Suárez", /2001-09-21/, DocPedro) #Pedro
```

### Insert con Relación (Expandido)
Ya que tenemos los clientes, vamos a registrar sus *pedidos*. Recordemos sus atributos requeridos:

```dzsql
EstadoPedido: ENUM
    EnEspera
    Entregado
    Cancelado

Pedido
    FechaSolicitud: DATE NOTNULL DEFAULT(NOW)

Pedido? >- Cliente
Pedido >- EstadoPedido

Pedido? > ProductoPedido < Producto
    Cantidad: NUMBER
```

Registraremos la siguiente lista de pedidos:
- Martín -> AHORA - En Espera [1 Agua, 1 Jugo]
- Juan -> AHORA - Entregado [2 Jugos, 3 Galletas]
- Pedro -> AHORA - Cancelado [5 Galletas]
- Pedro -> 12/07/2026 - Entregado [3 Aguas, 1 Galleta]

Un `Pedido` requiere de una lista de *Productos Pedidos*, pero, a diferencia de antes, ahora utilizaremos un *header expandido* que nos ayudará a evitar crear aliases.

Para eso, cambiaremos el *header* del insert. En lugar de el clásico header:

```dzsql
INSERT Pedido(FechaSolicitud, #Cliente, #EstadoPedido, #ProductoPedido[])
```

> Como un `Pedido` puede tener muchos `ProductoPedido`, usamos `#ProductoPedido[]` que nos permite insertar varias referencias a la vez.

Expandiremos `#ProductoPedido[]`:

```dzsql
INSERT Pedido(FechaSolicitud, #Cliente, #EstadoPedido, #ProductoPedido(Cantidad, #Producto)[])
```

De esta forma, no necesitamos *aliases*:

```dzsql
INSERT Pedido(FechaSolicitud, #Cliente, #EstadoPedido, #ProductoPedido(Cantidad, #Producto)[])
    (_, Martin, EnEspera, [
        (1, ProdAgua), 
        (1, ProdJugo)
    ])
    (_, Juan, Entregado, [
        (2, ProdJugo), 
        (3, ProdGalleta)
    ])
    (_, Pedro, Cancelado, [
        (5, ProdGalleta)
    ])
    (/2026-07-12/, Pedro, Entregado, [
        (3, ProdAgua), 
        (1, ProdGalleta)
    ])
```

### Insert de Herencia (Manual)
Si bien *Martín* y *Juan* son *Clientes*, ellos también son empleados del área de *delivery*.

Vamos a registrarlos como `Empleados`. Recordemos sus atributos requeridos:

```dzsql
Cliente.Empleado

Departamento: ENUM
    Recepcion
    Delivery
    Administracion

Empleado? >- Departamento
```

Como ambos ya son `Clientes`, y `Empleado` hereda de `Cliente`, vamos a pasar su referencia como `Clientes`.

```dzsql
INSERT Empleado(#this, #Departamento)
    (Martin, Delivery)
    (Juan, Delivery)
```

### Insert de Herencia (Expandido)
Ahora vamos a registrar a un nuevo *empleado*:
- Carla Quispe 10/11/2005 (Pasaporte 99999999) (Administracion)

Como es un `Empleado` completamente nuevo, y no tiene ningún registro como `Cliente`, podemos utilizar un *header expandido* para evitar aliases.

```dzsql
INSERT Cliente(Nombre, Apellido, FechaNacimiento, #Documento(Numero, #TipoDocumento)).Empleado(#Departamento)
    ("Carla", "Quispe", /2005-11-10/, (99999999, Pasaporte)).Empleado(Administracion)
```

### Insert sin Header
Si bien utilizar *headers expandidos* puede ayudar a tener cadenas de **`INSERT`** más limpias, estos mismos *headers* pueden volverse muy complejos hasta ilegibles. En vez de utilizar *headers expandidos y complejos*, podemos trabajar sin un header, dejando que ***DzSQL*** se encargue de mapear los valores automáticamente.

```dzsql
INSERT Cliente
    ("Carla", "Quispe", /2005-11-10/, (99999999, Pasaporte)).Empleado(Administracion)
```

Eso sí, de trabajar *sin header*, se deben incluir todos los atributos (incluso los que tiene *valor por defecto*) y el order de los mismos debe ser igual al order en que se definieron los atributos y relaciones en el *modelado*.

[DZSQL FILE (Data Inicial)](../TutorialFiles/data.dzsql)

---
*Siguiente [Tutorial: Queries](./query.md#queries)*