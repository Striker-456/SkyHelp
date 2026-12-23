# Seguimiento del ticket: estados y progreso

Cada ticket tiene un **estado** y un **progreso por etapas**. Puedes consultar ambos desde el módulo "Tickets". El botón "Ver" abre el detalle del ticket: los datos del equipo, el técnico y el domiciliario asignados, el diagnóstico y una línea de tiempo con cada etapa del servicio y su fecha. Puedes buscar tus tickets por texto (número, equipo, problema) y filtrarlos por estado o prioridad.

## Los 5 estados del ticket
| Estado | Qué significa | Qué sigue |
|---|---|---|
| **Abierto** | Ticket recién creado, aún sin atender. | El administrador asigna un técnico. |
| **Pendiente** | En espera de diagnóstico o de una acción posterior. Es el estado que tiene el ticket una vez asignado el técnico. | El técnico realiza y finaliza el diagnóstico. |
| **En preparación** | El diagnóstico terminó y el equipo se prepara para su entrega. | El administrador asigna un domiciliario. |
| **En ruta** | Un domiciliario lleva el equipo al cliente. | El domiciliario confirma la entrega. |
| **Resuelto** | El ticket se cerró: equipo entregado o problema solucionado. | Ninguna acción; queda en el historial. |

## El recorrido completo de un ticket
1. El cliente crea el ticket y aparece como **Abierto**.
2. El administrador asigna un técnico y el ticket pasa a **Pendiente**.
3. El técnico inicia el diagnóstico, lo finaliza y registra la falla encontrada, las pruebas realizadas, las observaciones y las recomendaciones. El ticket pasa a **En preparación**.
4. El administrador asigna un domiciliario (solo es posible cuando el diagnóstico ya está registrado) y el ticket pasa a **En ruta**.
5. El domiciliario entrega el equipo y confirma la entrega. El ticket pasa automáticamente a **Resuelto**.

Excepción: si el problema se solucionó sin necesidad de entrega, el administrador puede marcar el ticket como Resuelto manualmente.

## El progreso en 10 etapas
El técnico va actualizando el avance de la reparación, de 0 a 100 %, en 10 etapas fijas:
1. Ticket recibido
2. Equipo recibido
3. Diagnóstico iniciado
4. Inspección del equipo
5. Identificación de la falla
6. Pruebas de funcionamiento
7. Diagnóstico finalizado
8. En reparación
9. Reparación finalizada
10. Servicio finalizado

Cada cambio de etapa queda registrado con su fecha, y el cliente lo ve en la línea de tiempo del ticket.

## Las 4 prioridades
| Prioridad | Cuándo usarla |
|---|---|
| **Crítica** | El equipo es indispensable y está detenido (por ejemplo, un servidor caído). |
| **Alta** | Afecta el trabajo diario y no hay alternativa. |
| **Media** | Falla molesta pero que permite seguir trabajando. |
| **Baja** | Consultas, instalaciones o ajustes sin urgencia. |

## ¿Por qué mi ticket no avanza?
Lo más común es que espere una de estas acciones: que el administrador asigne un técnico (ticket Abierto), que el técnico termine el diagnóstico (ticket Pendiente) o que el administrador asigne un domiciliario (ticket En preparación). Si pasa mucho tiempo sin cambios, comunícate con el administrador del taller.
