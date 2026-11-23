# Lenguaje de red (DSL) — gramática y casos de prueba

## Tokens
| Token | Ejemplo | Descripción |
|---|---|---|
| Palabras clave | `EQUIPO PUERTO IP CAMINO VIA DESCRIPCION APAGADA` | No distinguen mayúsculas/minúsculas |
| Identificador | `R1`, `G0/0` | Nombre de dispositivo o interfaz |
| Dirección CIDR | `192.168.10.1/24`, `0.0.0.0/0` | Dígitos y puntos, con prefijo opcional |
| Cadena | `"Enlace a ISP"` | Texto entre comillas (una sola línea) |
| Llaves | `{` `}` | Abren/cierran un dispositivo |
| Comentario | `# texto` | Se ignora hasta fin de línea |

## Gramática (EBNF)
```
programa    = dispositivo { dispositivo } ;
dispositivo = "EQUIPO" IDENT "{" { interfaz | ruta } "}" ;
interfaz    = "PUERTO" IDENT "IP" CIDR [ "DESCRIPCION" CADENA ] [ "APAGADA" ] ;
ruta        = "CAMINO" CIDR "VIA" IP ;
```

## Fases y errores
| Fase | Qué revisa | Ejemplo de error |
|---|---|---|
| Léxica | Caracteres permitidos, cadenas cerradas | `Carácter no permitido: “@”` |
| Sintáctica | Que la estructura siga la gramática | `Se esperaba la palabra IP y se encontró “192.168.1.1/24”` |
| Semántica | IPv4/CIDR, red/broadcast, duplicados, solapes, gateway | `El gateway 10.9.9.9 no es alcanzable…` |

## Casos válidos
**V1 — Un router con ruta por defecto**
```
EQUIPO R1 {
  PUERTO G0/0 IP 192.168.10.1/24
  CAMINO 0.0.0.0/0 VIA 192.168.10.254
}
```
**V2 — Interfaz con descripción y apagada**
```
EQUIPO R2 {
  PUERTO G0/1 IP 10.0.0.1/30 DESCRIPCION "Enlace a ISP" APAGADA
}
```
**V3 — Dos dispositivos**
```
EQUIPO R1 { PUERTO G0/0 IP 10.0.0.1/24 }
EQUIPO R2 { PUERTO G0/0 IP 10.0.1.1/24 }
```

## Casos inválidos
| # | Código | Fase | Error esperado |
|---|---|---|---|
| I1 | `PUERTO G0/0 IP 192.168.10.300/24` | Semántica | IPv4 no válida |
| I2 | `PUERTO G0/0 IP 192.168.10.0/24` | Semántica | Es la dirección de red |
| I3 | Dos interfaces `G0/0` en el mismo dispositivo | Semántica | Interfaz ya definida |
| I4 | `CAMINO 0.0.0.0/0 VIA 10.9.9.9` sin interfaz en esa subred | Semántica | Gateway no alcanzable |
| I5 | Falta la llave `}` final | Sintáctica | Falta “}” para cerrar el dispositivo |
| I6 | `EQUIPO R1 { @ }` | Léxica | Carácter no permitido |
