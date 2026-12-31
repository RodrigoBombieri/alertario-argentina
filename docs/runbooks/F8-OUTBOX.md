# Outbox del servidor — inactivo

No hay avisos al usuario: este outbox no participa en la entrega actual y no tiene dispatcher.

Para diagnóstico de desarrollo: revisar estados, TTL, intentos y leases. `expire_notification_outbox()` expira eventos vencidos; no reabrirlos ni enviarlos manualmente. La cancelación de episodios cancela pendientes en la misma transacción.

Una futura activación requiere dispatcher, revalidación inmediatamente antes del envío, custodia de tokens y pruebas de crash. `accepted` significaría aceptación del proveedor, nunca lectura del usuario. No hay que completar esa ampliación para operar el alcance Android actual.
