CREATE TABLE IF NOT EXISTS usuarios (
    nombre VARCHAR(100) NOT NULL,
    contrasena VARCHAR(255) NOT NULL,
    PRIMARY KEY (nombre)
);

CREATE TABLE IF NOT EXISTS sesiones (
    id INT NOT NULL AUTO_INCREMENT,
    nombre_usuario VARCHAR(100) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_sesiones_nombre_usuario (nombre_usuario),
    FOREIGN KEY (nombre_usuario) REFERENCES usuarios (nombre)
);

CREATE TABLE IF NOT EXISTS modelos (
    nombre VARCHAR(255) NOT NULL,
    nombre_usuario_creador VARCHAR(100) NOT NULL,
    descripcion TEXT NOT NULL,
    precio DECIMAL(18, 2) NOT NULL,
    fecha_entrega_prometida DATETIME NOT NULL,
    stock_inicial INT NOT NULL,
    imagen VARCHAR(1024) NULL,
    disponible BOOLEAN NOT NULL,
    PRIMARY KEY (nombre),
    FOREIGN KEY (nombre_usuario_creador) REFERENCES usuarios (nombre)
);

CREATE TABLE IF NOT EXISTS reservas (
    id INT NOT NULL AUTO_INCREMENT,
    nombre_usuario VARCHAR(100) NOT NULL,
    nombre_modelo VARCHAR(255) NOT NULL,
    precio_reservado DECIMAL(18, 2) NOT NULL,
    fecha_creacion DATETIME NOT NULL,
    fecha_ultima_actualizacion DATETIME NOT NULL,
    estado VARCHAR(20) NOT NULL,
    id_pago INT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_reservas_id_pago (id_pago),
    FOREIGN KEY (nombre_usuario) REFERENCES usuarios (nombre),
    FOREIGN KEY (nombre_modelo) REFERENCES modelos (nombre) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS acciones_de_usuario (
    id INT NOT NULL AUTO_INCREMENT,
    nombre_usuario VARCHAR(100) NOT NULL,
    tipo VARCHAR(30) NOT NULL,
    detalle TEXT NULL,
    fecha DATETIME NOT NULL,
    PRIMARY KEY (id),
    FOREIGN KEY (nombre_usuario) REFERENCES usuarios (nombre)
);