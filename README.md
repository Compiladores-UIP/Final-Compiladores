<h1 align="center">Proyectos de Compiladores</h1>

<p align="center">Examen final · Universidad Interamericana de Panamá</p>

<p align="center">
  <a href="#los-proyectos">Los proyectos</a> ·
  <a href="#demos-en-línea">Demos en línea</a> ·
  <a href="#abrir-la-web">Abrir la web</a>
</p>

<p align="center">
  <img src="docs/portada.png" width="960" alt="Portada de Proyectos de Compiladores con una vista del código fuente y la salida generada." />
</p>

## Los proyectos

Cinco grupos aplicaron técnicas de compilación a problemas distintos. Un lenguaje puede describir una red, definir los recursos de una API o programar el comportamiento de una nave. Cada entrega documenta cómo pasa del código fuente a su resultado.

| Grupo | Proyecto | Qué hace | Integrantes |
| :--- | :--- | :--- | :--- |
| **01** | [Configuración de redes](Grupo-Redes-DSL/README.md) | Traduce un DSL de redes a configuración Cisco IOS y JSON. | Aaron Fehrenbach, Daniela Insturaín y Eurys Rodriguez |
| **02** | [Forja · API REST](Grupo-API-REST-DSL/README.md) | Compila recursos definidos en un DSL y permite probar sus operaciones en un estudio web. | Gil Ortiz, Franklin Leon y Diego Herrera |
| **03** | **Compilador de esquemas de bases de datos** | Pendiente de publicación. | Ana Vallarino y Josimar |
| **04** | [Byte Wars · Mini máquina virtual](Grupo-ByteWars_ByteCode/ByteWars_ByteCode/README.md) | Compila programas BWL a bytecode. Una máquina virtual ejecuta las instrucciones que controlan una nave en un juego 2D. | Karen Arauz y Carlos Zachrisson |
| **05** | [Generador MVC desde DSL](Grupo-5-MVC-DSL/README.md) | Genera modelos, controladores y vistas de una aplicación Flask a partir de un esquema. | Alonso Pinzón, Miguel Mes y Carlos Contreras |

## Demos en línea

- **Forja.** Define un recurso y sigue el recorrido desde su compilación hasta las operaciones de la API. [Abrir el estudio de Forja](https://forja-eight-mu.vercel.app/estudio)
- **Byte Wars.** Edita un programa BWL y observa cómo sus instrucciones controlan la nave. [Abrir Byte Wars](https://bytewars.zachrissondev.com/)

## Abrir la web

Clona el repositorio y abre `index.html` en tu navegador. La portada usa HTML y CSS y se puede abrir directamente desde el disco.

```sh
git clone https://github.com/Compiladores-UIP/Final-Compiladores.git
cd Final-Compiladores
```

Para ejecutar un compilador por separado, abre el README de su grupo y sigue sus instrucciones.
