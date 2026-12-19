using System.Globalization;
using SecurePasswords;

const string DefaultSymbols = "!@#$%^&*()-_=+[]{}|;:,.<>?/~`";

int passed = 0;
int failed = 0;

void AssertTrue(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

void AssertThrows<TException>(Action action, string message) where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        return;
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            $"{message} (se lanzó {ex.GetType().Name} en lugar de {typeof(TException).Name})"
        );
    }

    throw new InvalidOperationException($"{message} (no lanzó excepción)");
}

void RunTest(string name, Func<string?> test)
{
    try
    {
        string? detail = test();
        passed++;
        string suffix = !string.IsNullOrEmpty(detail) ? $" ({detail})" : string.Empty;
        Console.WriteLine($"[PASS] {name}{suffix}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"[FAIL] {name} -> {ex.Message}");
    }
}

void RunVoidTest(string name, Action test)
{
    RunTest(name, () =>
    {
        test();
        return null;
    });
}

RunVoidTest("GetUnbiasedIndex(): límite inferior (< 1) lanza excepción", () =>
{
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.GetUnbiasedIndex(0),
        "Esperaba excepción con 0"
    );
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.GetUnbiasedIndex(-5),
        "Esperaba excepción con -5"
    );
});

RunVoidTest("GetUnbiasedIndex(): límite superior (> 256) lanza excepción", () =>
{
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.GetUnbiasedIndex(257),
        "Esperaba excepción con 257"
    );
});

RunVoidTest("GetUnbiasedIndex(): límites válidos (1 y 256) dentro de rango", () =>
{
    int min = PasswordGenerator.GetUnbiasedIndex(1);
    AssertTrue(min == 0, "GetUnbiasedIndex(1) debe devolver 0");

    int max = PasswordGenerator.GetUnbiasedIndex(256);
    AssertTrue(max is >= 0 and < 256, "GetUnbiasedIndex(256) debe estar en 0..255");
});

RunVoidTest("SecureShuffle(): arreglo nulo lanza excepción", () =>
{
    AssertThrows<ArgumentNullException>(
        () => PasswordGenerator.SecureShuffle((int[])null!),
        "Esperaba excepción con arreglo nulo"
    );
});

RunVoidTest("SecureShuffle(): arreglo con más de 256 elementos lanza excepción", () =>
{
    int[] items = Enumerable.Range(0, 257).ToArray();
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.SecureShuffle(items),
        "Esperaba excepción con 257 elementos"
    );
});

RunVoidTest("SecureShuffle(): arreglo de 256 elementos preserva todos los valores", () =>
{
    int[] expected = Enumerable.Range(0, 256).ToArray();
    int[] items = Enumerable.Range(0, 256).ToArray();
    PasswordGenerator.SecureShuffle(items);
    AssertTrue(items.Length == 256, "Debe mantener 256 elementos");
    Array.Sort(items);
    AssertTrue(items.SequenceEqual(expected), "Debe preservar exactamente los mismos elementos");
});

RunVoidTest("SecureShuffle(): Span vacío y de 1 elemento no fallan", () =>
{
    Span<int> empty = Span<int>.Empty;
    PasswordGenerator.SecureShuffle(empty);

    int[] single = [42];
    PasswordGenerator.SecureShuffle(single.AsSpan());
    AssertTrue(single[0] == 42, "Un elemento único debe permanecer intacto");
});

RunVoidTest("SecureShuffle(): slice parcial de Span solo mezcla el rango indicado", () =>
{
    int[] items = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9];
    PasswordGenerator.SecureShuffle(items.AsSpan(2, 5));

    AssertTrue(items[0] == 0 && items[1] == 1, "Los índices anteriores al slice deben permanecer intactos");
    AssertTrue(items[7] == 7 && items[8] == 8 && items[9] == 9, "Los índices posteriores al slice deben permanecer intactos");

    int[] slice = items[2..7];
    Array.Sort(slice);
    AssertTrue(slice.SequenceEqual([2, 3, 4, 5, 6]), "El slice debe preservar exactamente los elementos 2..6");
});

RunVoidTest("GenerateSecurePassword(): longitudes válidas límite (8, 16, 256)", () =>
{
    foreach (int len in new[] { 8, 16, 256 })
    {
        string password = PasswordGenerator.GenerateSecurePassword(length: len);
        AssertTrue(password.Length == len, $"Esperaba longitud {len}");
    }
});

RunVoidTest("GenerateSecurePassword(): longitudes inválidas (< 8 o > 256) lanzan excepción", () =>
{
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.GenerateSecurePassword(length: 7),
        "Esperaba excepción con longitud 7"
    );
    AssertThrows<ArgumentOutOfRangeException>(
        () => PasswordGenerator.GenerateSecurePassword(length: 257),
        "Esperaba excepción con longitud 257"
    );
});

RunVoidTest("GenerateSecurePassword(): categorías obligatorias presentes (números, minúsculas, mayúsculas, símbolos y espacios)", () =>
{
    for (int i = 0; i < 20; i++)
    {
        string password = PasswordGenerator.GenerateSecurePassword(length: 16, useSpaces: true);
        AssertTrue(password.Length == 16, "Longitud debe ser 16");
        AssertTrue(password.Any(c => c is >= '0' and <= '9'), "Falta un número");
        AssertTrue(password.Any(c => c is >= 'a' and <= 'z'), "Falta una minúscula");
        AssertTrue(password.Any(c => c is >= 'A' and <= 'Z'), "Falta una mayúscula");
        AssertTrue(password.Any(c => DefaultSymbols.Contains(c)), "Falta un símbolo");
        AssertTrue(password.Contains(' '), "Falta un espacio");
    }
});

RunVoidTest("GenerateSecurePassword(): todas las categorías desactivadas lanza excepción", () =>
{
    AssertThrows<ArgumentException>(
        () => PasswordGenerator.GenerateSecurePassword(
            useNumbers: false,
            useLowercase: false,
            useUppercase: false,
            useSymbols: false,
            useSpaces: false
        ),
        "Esperaba excepción al desactivar todas las categorías"
    );
});

RunVoidTest("GenerateSecurePassword(): customSymbols null o vacío usa símbolos por defecto", () =>
{
    foreach (string? custom in new[] { null, string.Empty })
    {
        string password = PasswordGenerator.GenerateSecurePassword(
            length: 12,
            useNumbers: false,
            useLowercase: false,
            useUppercase: false,
            useSymbols: true,
            customSymbols: custom
        );

        AssertTrue(password.Length == 12, "La longitud debe ser 12");
        AssertTrue(password.All(c => DefaultSymbols.Contains(c)), "Todos los caracteres deben pertenecer a los símbolos por defecto");
    }
});

RunVoidTest("GenerateSecurePassword(): customSymbols con 300 duplicados no falla", () =>
{
    string password = PasswordGenerator.GenerateSecurePassword(
        length: 12,
        customSymbols: new string('!', 300)
    );
    AssertTrue(password.Length == 12, "La longitud debe ser 12");
    AssertTrue(password.Contains('!'), "Debe incluir el símbolo !");
});

RunTest("GenerateSecurePassword(): customSymbols \"!!!@\" deduplica sin sesgo (2000 muestras)", () =>
{
    int bangCount = 0;
    int atCount = 0;
    const int trials = 2000;

    for (int i = 0; i < trials; i++)
    {
        string password = PasswordGenerator.GenerateSecurePassword(
            length: 8,
            useNumbers: false,
            useLowercase: false,
            useUppercase: false,
            useSymbols: true,
            customSymbols: "!!!@"
        );

        foreach (char c in password)
        {
            if (c == '!')
            {
                bangCount++;
            }
            else if (c == '@')
            {
                atCount++;
            }
        }
    }

    int total = bangCount + atCount;
    double ratioBang = (double)bangCount / total;
    double ratioAt = (double)atCount / total;

    AssertTrue(
        ratioBang is > 0.45 and < 0.55,
        string.Create(CultureInfo.InvariantCulture, $"Sesgo detectado: ratio ! = {ratioBang}")
    );

    return string.Create(
        CultureInfo.InvariantCulture,
        $"ratio ! = {ratioBang:F4}, ratio @ = {ratioAt:F4}"
    );
});

RunVoidTest("GenerateSecurePassword(): customSymbols con Unicode, pares subrogados o espacios lanza excepción", () =>
{
    AssertThrows<ArgumentException>(
        () => PasswordGenerator.GenerateSecurePassword(customSymbols: "ñ$"),
        "Esperaba excepción con Unicode"
    );
    AssertThrows<ArgumentException>(
        () => PasswordGenerator.GenerateSecurePassword(customSymbols: "🔐$"),
        "Esperaba excepción con par subrogado"
    );
    AssertThrows<ArgumentException>(
        () => PasswordGenerator.GenerateSecurePassword(customSymbols: "! @"),
        "Esperaba excepción con espacio en customSymbols"
    );
});

RunVoidTest("GenerateSecurePassword(): customSymbols inválido ignorado si useSymbols = false", () =>
{
    string password = PasswordGenerator.GenerateSecurePassword(
        useSymbols: false,
        customSymbols: "ñ "
    );
    AssertTrue(password.Length == 16, "La longitud debe ser 16");
    AssertTrue(
        password.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'z') or (>= 'A' and <= 'Z')),
        "Solo debe contener alfanuméricos"
    );
});

Console.WriteLine();
Console.WriteLine($"Resultado: {passed} pasaron, {failed} fallaron.");

return failed > 0 ? 1 : 0;
