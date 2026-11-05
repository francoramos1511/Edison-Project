USE edison_estadisticas;

-- Contador por modelo: se actualiza en cada reserva.confirmada y venta.registrada.
CREATE TABLE IF NOT EXISTS estadisticas_modelo (
    modelo VARCHAR(255) NOT NULL,
    cantidad_reservas_confirmadas INT NOT NULL DEFAULT 0,
    cantidad_ventas_acreditadas INT NOT NULL DEFAULT 0,
    total_facturado DECIMAL(18, 2) NOT NULL DEFAULT 0,
    PRIMARY KEY (modelo)
);

-- Guarda el id de cada evento ya aplicado, para no contarlo dos veces si RabbitMQ lo reentrega.
CREATE TABLE IF NOT EXISTS eventos_procesados (
    evento_id CHAR(36) NOT NULL,
    tipo_evento VARCHAR(50) NOT NULL,
    fecha_procesado DATETIME NOT NULL,
    PRIMARY KEY (evento_id)
);
