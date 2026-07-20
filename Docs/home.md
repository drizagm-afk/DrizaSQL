# Introduction
## Qué es DzSQL?
DzSQL es una herramienta *open source* para el *modelado de base de datos*. Su propósito es *defines el modelo una vez, y DzSQL genera lo demás por ti*.

El alcance actual de DzSQL permite generar:
- **Base de Datos:** Esquema de base de datos. En *OracleSQL*.
- **Backend:** Modelos, repositorios, servicios, DTOs. En *Java Spring*.
- **Frontend:** DTOs. En *Angular TS*.
- **Diagramas:** Conceptual, Lógico y Físico de base de datos.
- **Documentación:** En *Markdown*

## Instalación
DzSQL está escrito en **C#**, por lo que es necesario tener instalado el [*Runtime* o *SDK* para *.NET 9*](https://dotnet.microsoft.com/es-es/download/dotnet/9.0).

Para ejecutar la instalación de **DzSQL**, escribe el siguiente comando en la *terminal*:

```bash
dotnet tool install --global DzSQL
```

Y listo, puedes verificar que la instalación ha sido exitosa con el comando:

```bash
dzsql --help
```

### VS Code Extension (FUTURE V1.1)
DzSQL también cuenta con una extensión de VS Code para herramientas de depuración, autocompletado y generación de diagramas en tiempo real.

Puedes encontrarla bajo el nombre de **DrizaSQL** por el autor **DevDriz**.

## Documentación
La documentación de DzSQL se desglosa en dos partes, un *Tutorial* y la *Referencia* completa.

> Las secciones enmarcadas con *(FUTURE VX.X)* hacen referencia a que dicha funcionalidad está pensada, pero será incluida en una futura versión.

### Tutorial
En esta primera parte del *tutorial*, construirás el *modelado de un negocio* desde cero, introduciendo de poco en poco las capacidades de DzSQL cuando sean necesarias.

1. **[Modelado](./Tutorial/model.md#modelado):** Definiendo las entidades, atributos y relaciones.
2. **[Queries (FUTURE V1.2)](./Tutorial/query.md#queries):** Definiendo consultas reutilizables para leer la data.

Y finalmente, usando generadores, convertiremos todo lo definido automáticamente en un esquema de SQL, backend, frontend funcionales, incluyendo diagramas y documentación del proyecto.

### Referencia
Referencia exhaustiva de cada función y capacidad de DzSQL. *Busca y encuentra.*

---
*Siguiente [Tutorial: Modelado](./Tutorial/model.md#modelado)*