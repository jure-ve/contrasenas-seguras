# Secure Password Generator

[Español](README.md) | **English**

Educational and verified implementation of a password generator using cryptographic randomness, unbiased modular sampling, and explicit input validation.

This repository stems from the technical review of the [original article published in January 2026](https://juredev.com/en/blog/2026/create-strong-passwords-php-cryptographically-secure-generator/) and serves as a common baseline to compare cryptographic primitives, API design, and implementation decisions across **PHP**, **Go**, **C#**, and **Rust**.

## Algorithm Properties

- **Cryptographic randomness:** pulls entropy from the operating system via `random_bytes()` (CSPRNG), instead of using non-cryptographic generators such as `rand()` or `mt_rand()`.
- **Rejection sampling without modulo bias:** uses the full byte space (`intdiv(256, $max) * $max`) and discards values outside the uniform range.
- **Fisher-Yates shuffle with cryptographically secure selection:** picks each position via `getUnbiasedIndex()` after normalizing array keys with `array_values()`. Supports lists, associative arrays, and sparse keys.
- **Explicit configuration validation:** throws `InvalidArgumentException` for lengths outside `8..256`, configurations with no active categories, and custom symbols outside printable ASCII without spaces (`\x21-\x7E`).
- **Pre-deduplication:** removes duplicate symbols before picking mandatory characters for each category and building the overall character pool.

> **Note on modern PHP:** this manual implementation is intended for educational purposes. In production projects, prefer PHP's native primitives such as `random_int()` (PHP 7.0+) or `Random\Randomizer` with `Random\Engine\Secure` (PHP 8.2+). The `Randomizer` class provides `shuffleArray()` and `shuffleBytes()`, while `getBytesFromString()` is available since PHP 8.3. These APIs remove the need to implement sampling and shuffling manually.
>
> **Note on modern .NET:** similarly in C#, production applications should use the native primitives in `System.Security.Cryptography.RandomNumberGenerator`, such as `RandomNumberGenerator.GetInt32()`, `RandomNumberGenerator.Shuffle()` (.NET 8+), and `RandomNumberGenerator.GetString()` (.NET 8+), rather than reimplementing sampling and shuffling manually.

## Repository Structure

```text
.
├── src/
│   ├── csharp/
│   │   ├── Example/
│   │   │   ├── Example.csproj
│   │   │   └── Program.cs              # Usage example
│   │   ├── PasswordGenerator/
│   │   │   ├── PasswordGenerator.cs    # Implementation
│   │   │   └── PasswordGenerator.csproj
│   │   ├── Tests/
│   │   │   ├── Program.cs              # 17-test suite
│   │   │   └── Tests.csproj
│   │   └── PasswordGenerator.slnx      # .NET 10 solution
│   └── php/
│       ├── password_generator.php      # Implementation
│       ├── example.php                 # Usage example
│       └── tests.php                   # 15-test suite
├── .gitignore
├── LICENSE
├── README.en.md
└── README.md
```

## Series Status

| Language | Status | Article | Code |
|---|---|---|---|
| PHP | Available | [Review article](https://juredev.com/en/blog/2026/reviewing-php-password-generator-fixes-and-improvements/) | [src/php/](src/php/) |
| Go | Coming soon | — | — |
| C# | Available | [C# article](https://juredev.com/en/blog/2026/porting-secure-password-generator-to-csharp-dotnet/) | [src/csharp/](src/csharp/) |
| Rust | Coming soon | — | — |

## How to Run (PHP)

### Requirements

- PHP **8.1+**.
- No external dependencies required.

### Commands

From the repository root:

```bash
# Check syntax
php -l src/php/password_generator.php
php -l src/php/example.php
php -l src/php/tests.php

# Run the example
php src/php/example.php

# Run the test suite
php src/php/tests.php
```

The current suite includes 15 functional and validation tests.

## How to Run (C#)

### Requirements

- .NET SDK **10.0+**.
- No external dependencies required.

### Commands

From the repository root:

```bash
# Build the solution
dotnet build src/csharp/PasswordGenerator.slnx

# Run the example
dotnet run --project src/csharp/Example

# Run the test suite
dotnet run --project src/csharp/Tests
```

The current C# suite includes 17 functional and validation tests.

## Scope and Limitations

This implementation has an educational purpose: it makes it easy to examine uniform sampling, Fisher-Yates shuffling, and password generation with mandatory character categories.

Its limits are intentional by design:

- Supported length: between 8 and 256 characters.
- Character set: printable ASCII.
- Index sampling operates on a single byte.
- The resulting distribution is conditioned by selecting mandatory characters per category; this does not guarantee that every valid password has the exact same probability.

For real-world applications, evaluate the language's native cryptographic APIs and the password policies of the target system.

## Security Note

Generating a strong password does not replace protecting it across the rest of its lifecycle:

- Always store passwords using dedicated functions such as `password_hash()`.
- Protect them in transit over encrypted channels.
- Avoid logging passwords in log files, error messages, or debug output.
- Do not reuse passwords across services.

Security depends as much on storage, transmission, and subsequent credential handling as it does on generation.

## License

This project is distributed under the MIT License. See [LICENSE](LICENSE) for details.
