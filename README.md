# Generador de contraseñas seguras

**Español** | [English](README.en.md)

Implementación didáctica y verificada de un generador de contraseñas con aleatoriedad criptográfica, muestreo sin sesgo modular y validación explícita de entradas.

Este repositorio nace de la revisión técnica del [artículo original publicado en enero de 2026](https://juredev.com/blog/2026/01/crea-contrasenas-realmente-fuertes-en-php-generador-seguro-con-aleatoriedad-criptografica-y-sin-sesgos/) y sirve como base común para comparar las primitivas criptográficas, el diseño de APIs y las decisiones de implementación entre **PHP**, **Go**, **C#** y **Rust**.

## Propiedades del algoritmo

- **Aleatoriedad criptográfica:** obtiene entropía del sistema operativo mediante `random_bytes()` (CSPRNG), en lugar de utilizar generadores no criptográficos como `rand()` o `mt_rand()`.
- **Rejection sampling sin sesgo modular:** aprovecha el espacio completo de un byte (`intdiv(256, $max) * $max`) y descarta los valores fuera del rango uniforme.
- **Mezclado Fisher-Yates con selección criptográficamente segura:** selecciona cada posición mediante `getUnbiasedIndex()`, después de normalizar los índices con `array_values()`. Admite listas, arreglos asociativos y claves dispersas.
- **Validación explícita de configuraciones:** rechaza mediante `InvalidArgumentException` las longitudes fuera del rango `8..256`, las configuraciones sin categorías activas y los símbolos personalizados que no pertenecen al rango ASCII imprimible sin espacios (`\x21-\x7E`).
- **Deduplicación previa:** elimina símbolos duplicados antes de seleccionar los caracteres obligatorios de cada categoría y construir el conjunto general de caracteres.

> **Nota sobre PHP moderno:** esta implementación manual tiene una finalidad didáctica. En proyectos de producción es preferible utilizar las primitivas nativas de PHP, como `random_int()` (PHP 7.0+) o `Random\Randomizer` con `Random\Engine\Secure` (PHP 8.2+). La clase `Randomizer` ofrece métodos como `shuffleArray()` y `shuffleBytes()`; `getBytesFromString()` está disponible desde PHP 8.3. Estas APIs evitan tener que implementar manualmente el muestreo y el mezclado.
>
> **Nota sobre .NET moderno:** de forma equivalente en C#, las aplicaciones reales deben utilizar directamente las primitivas nativas de `System.Security.Cryptography.RandomNumberGenerator`, como `RandomNumberGenerator.GetInt32()`, `RandomNumberGenerator.Shuffle()` (.NET 8+) y `RandomNumberGenerator.GetString()` (.NET 8+), en lugar de reimplementar manualmente el muestreo y el mezclado.

## Estructura del repositorio

```text
.
├── src/
│   ├── csharp/
│   │   ├── Example/
│   │   │   ├── Example.csproj
│   │   │   └── Program.cs              # Ejemplo de uso
│   │   ├── PasswordGenerator/
│   │   │   ├── PasswordGenerator.cs    # Implementación
│   │   │   └── PasswordGenerator.csproj
│   │   ├── Tests/
│   │   │   ├── Program.cs              # Batería de 17 pruebas
│   │   │   └── Tests.csproj
│   │   └── PasswordGenerator.slnx      # Solución .NET 10
│   └── php/
│       ├── password_generator.php      # Implementación
│       ├── example.php                 # Ejemplo de uso
│       └── tests.php                   # Batería de 15 pruebas
├── .gitignore
├── LICENSE
├── README.en.md
└── README.md
```

## Estado de la serie

| Lenguaje | Estado | Artículo | Código |
|---|---|---|---|
| PHP | Disponible | [Artículo de revisión](https://juredev.com/blog/2026/12/revisando-nuestro-generador-de-contrasenas-en-php-que-estaba-bien-que-podia-mejorar-y-como-corregirlo/) | [src/php/](src/php/) |
| Go | Próximamente | — | — |
| C# | Disponible | [Artículo de C#](https://juredev.com/blog/2026/12/generador-contrasenas-seguras-a-csharp-tipos-span-criptografia-net/) | [src/csharp/](src/csharp/) |
| Rust | Próximamente | — | — |

## Cómo ejecutar (PHP)

### Requisitos

- PHP **8.1+**.
- No requiere dependencias externas.

### Comandos

Desde la raíz del repositorio:

```bash
# Verificar sintaxis
php -l src/php/password_generator.php
php -l src/php/example.php
php -l src/php/tests.php

# Ejecutar el ejemplo
php src/php/example.php

# Ejecutar la batería de pruebas
php src/php/tests.php
```

La suite actual contiene 15 pruebas funcionales y de validación.

## Cómo ejecutar (C#)

### Requisitos

- .NET SDK **10.0+**.
- No requiere dependencias externas.

### Comandos

Desde la raíz del repositorio:

```bash
# Compilar la solución
dotnet build src/csharp/PasswordGenerator.slnx

# Ejecutar el ejemplo
dotnet run --project src/csharp/Example

# Ejecutar la batería de pruebas
dotnet run --project src/csharp/Tests
```

La suite actual en C# contiene 17 pruebas funcionales y de validación.

## Alcance y limitaciones

Esta implementación tiene una finalidad didáctica: permite estudiar el muestreo uniforme, el mezclado Fisher-Yates y la generación de contraseñas con categorías obligatorias.

Sus límites forman parte del diseño:

- Longitud admitida: entre 8 y 256 caracteres.
- Conjunto de caracteres: ASCII imprimible.
- El muestreo de índices utiliza un único byte.
- La distribución resultante está condicionada por la selección de caracteres obligatorios por categoría; no implica que todas las contraseñas válidas tengan exactamente la misma probabilidad.

Para aplicaciones reales, conviene evaluar las APIs criptográficas nativas del lenguaje y las políticas de contraseñas del sistema donde se integrará el generador.

## Nota de seguridad

Generar una contraseña segura no sustituye su protección durante el resto del ciclo de vida:

- Almacena las contraseñas utilizando funciones dedicadas como `password_hash()`.
- Protégelas durante su transmisión mediante canales cifrados.
- Evita incluirlas en logs, mensajes de error o registros de depuración.
- No reutilices contraseñas entre servicios.

La seguridad depende tanto de la generación como del almacenamiento, la transmisión y el manejo posterior de las credenciales.

## Licencia

Este proyecto se distribuye bajo la licencia MIT. Consulta el archivo [LICENSE](LICENSE) para más detalles.