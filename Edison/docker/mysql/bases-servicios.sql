CREATE DATABASE IF NOT EXISTS edison_pagos;
CREATE DATABASE IF NOT EXISTS edison_estadisticas;

GRANT ALL PRIVILEGES ON edison_pagos.* TO 'edison'@'%';
GRANT ALL PRIVILEGES ON edison_estadisticas.* TO 'edison'@'%';
FLUSH PRIVILEGES;
