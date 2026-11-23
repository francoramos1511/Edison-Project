USE edison_pagos;

CREATE TABLE IF NOT EXISTS reservas (
    id_reserva INT NOT NULL,
    usuario VARCHAR(100) NOT NULL,
    modelo VARCHAR(255) NOT NULL,
    precio DECIMAL(18, 2) NOT NULL,
    estado VARCHAR(20) NOT NULL,
    id_pago_acreditado INT NULL,
    PRIMARY KEY (id_reserva)
);

CREATE TABLE IF NOT EXISTS pagos (
    id INT NOT NULL AUTO_INCREMENT,
    id_reserva INT NOT NULL,
    monto DECIMAL(18, 2) NOT NULL,
    estado VARCHAR(20) NOT NULL,
    fecha DATETIME NOT NULL,
    PRIMARY KEY (id),
    FOREIGN KEY (id_reserva) REFERENCES reservas (id_reserva)
);
