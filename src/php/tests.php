<?php

declare(strict_types=1);

require_once __DIR__ . '/password_generator.php';

$passed = 0;
$failed = 0;

function assertTrue(bool $condition, string $message): void
{
    if (!$condition) {
        throw new RuntimeException($message);
    }
}

function assertThrows(callable $fn, string $expectedClass, string $message): void
{
    try {
        $fn();
    } catch (Throwable $e) {
        if ($e instanceof $expectedClass) {
            return;
        }

        throw new RuntimeException(
            sprintf('%s (se lanzó %s en lugar de %s)', $message, get_class($e), $expectedClass)
        );
    }

    throw new RuntimeException(sprintf('%s (no lanzó excepción)', $message));
}

function runTest(string $name, callable $test): void
{
    global $passed, $failed;

    try {
        $detail = $test();
        $passed++;
        $suffix = is_string($detail) && $detail !== '' ? " ($detail)" : '';
        echo "[PASS] $name$suffix" . PHP_EOL;
    } catch (Throwable $e) {
        $failed++;
        echo "[FAIL] $name -> {$e->getMessage()}" . PHP_EOL;
    }
}

runTest('getUnbiasedIndex(): límite inferior (< 1) lanza excepción', function (): void {
    assertThrows(fn () => getUnbiasedIndex(0), InvalidArgumentException::class, 'Esperaba excepción con 0');
    assertThrows(fn () => getUnbiasedIndex(-5), InvalidArgumentException::class, 'Esperaba excepción con -5');
});

runTest('getUnbiasedIndex(): límite superior (> 256) lanza excepción', function (): void {
    assertThrows(fn () => getUnbiasedIndex(257), InvalidArgumentException::class, 'Esperaba excepción con 257');
});

runTest('getUnbiasedIndex(): límites válidos (1 y 256) dentro de rango', function (): void {
    $min = getUnbiasedIndex(1);
    assertTrue($min === 0, 'getUnbiasedIndex(1) debe devolver 0');

    $max = getUnbiasedIndex(256);
    assertTrue($max >= 0 && $max < 256, 'getUnbiasedIndex(256) debe estar en 0..255');
});

runTest('secureShuffle(): arreglo con más de 256 elementos lanza excepción', function (): void {
    $items = range(0, 256); // 257 elementos
    assertThrows(function () use ($items): void {
        secureShuffle($items);
    }, InvalidArgumentException::class, 'Esperaba excepción con 257 elementos');
});

runTest('secureShuffle(): arreglo de 256 elementos preserva todos los valores', function (): void {
    $items = range(0, 255);
    secureShuffle($items);
    assertTrue(count($items) === 256, 'Debe mantener 256 elementos');
    sort($items);
    assertTrue($items === range(0, 255), 'Debe preservar exactamente los mismos elementos');
});

runTest('secureShuffle(): arreglo asociativo normaliza índices y preserva valores', function (): void {
    $items = ['a' => '1', 'b' => '2', 'c' => '3', 'd' => '4'];
    secureShuffle($items);
    assertTrue(array_is_list($items), 'Debe normalizar a lista indexada desde 0');
    assertTrue(count($items) === 4, 'Debe conservar 4 elementos');
    sort($items);
    assertTrue($items === ['1', '2', '3', '4'], 'Debe preservar los mismos valores');
});

runTest('secureShuffle(): arreglo con claves dispersas normaliza índices y preserva valores', function (): void {
    $items = [2 => 'x', 10 => 'y', 42 => 'z', 99 => 'w'];
    secureShuffle($items);
    assertTrue(array_is_list($items), 'Debe normalizar a lista indexada desde 0');
    assertTrue(count($items) === 4, 'Debe conservar 4 elementos');
    sort($items);
    assertTrue($items === ['w', 'x', 'y', 'z'], 'Debe preservar los mismos valores');
});

runTest('generateSecurePassword(): longitudes válidas límite (8, 16, 256)', function (): void {
    foreach ([8, 16, 256] as $len) {
        $password = generateSecurePassword(length: $len);
        assertTrue(strlen($password) === $len, "Esperaba longitud $len");
    }
});

runTest('generateSecurePassword(): longitudes inválidas (< 8 o > 256) lanzan excepción', function (): void {
    assertThrows(fn () => generateSecurePassword(length: 7), InvalidArgumentException::class, 'Esperaba excepción con longitud 7');
    assertThrows(fn () => generateSecurePassword(length: 257), InvalidArgumentException::class, 'Esperaba excepción con longitud 257');
});

runTest('generateSecurePassword(): categorías obligatorias presentes (números, minúsculas, mayúsculas, símbolos y espacios)', function (): void {
    for ($i = 0; $i < 20; $i++) {
        $password = generateSecurePassword(length: 16, useSpaces: true);
        assertTrue(strlen($password) === 16, 'Longitud debe ser 16');
        assertTrue((bool) preg_match('/[0-9]/', $password), 'Falta un número');
        assertTrue((bool) preg_match('/[a-z]/', $password), 'Falta una minúscula');
        assertTrue((bool) preg_match('/[A-Z]/', $password), 'Falta una mayúscula');
        assertTrue((bool) preg_match('/[!@#$%^&*()\-_=+\[\]{}|;:,.<>?\/~`]/', $password), 'Falta un símbolo');
        assertTrue(str_contains($password, ' '), 'Falta un espacio');
    }
});

runTest('generateSecurePassword(): todas las categorías desactivadas lanza excepción', function (): void {
    assertThrows(
        fn () => generateSecurePassword(
            useNumbers: false,
            useLowercase: false,
            useUppercase: false,
            useSymbols: false,
            useSpaces: false
        ),
        InvalidArgumentException::class,
        'Esperaba excepción al desactivar todas las categorías'
    );
});

runTest('generateSecurePassword(): customSymbols con 300 duplicados no falla', function (): void {
    $password = generateSecurePassword(length: 12, customSymbols: str_repeat('!', 300));
    assertTrue(strlen($password) === 12, 'La longitud debe ser 12');
    assertTrue(str_contains($password, '!'), 'Debe incluir el símbolo !');
});

runTest('generateSecurePassword(): customSymbols "!!!@" deduplica sin sesgo (2000 muestras)', function (): string {
    $counts = ['!' => 0, '@' => 0];
    $trials = 2000;

    for ($i = 0; $i < $trials; $i++) {
        $password = generateSecurePassword(
            length: 8,
            useNumbers: false,
            useLowercase: false,
            useUppercase: false,
            useSymbols: true,
            customSymbols: '!!!@'
        );

        $counts['!'] += substr_count($password, '!');
        $counts['@'] += substr_count($password, '@');
    }

    $total = $counts['!'] + $counts['@'];
    $ratioBang = $counts['!'] / $total;
    $ratioAt = $counts['@'] / $total;

    assertTrue($ratioBang > 0.45 && $ratioBang < 0.55, "Sesgo detectado: ratio ! = $ratioBang");

    return sprintf('ratio ! = %.4f, ratio @ = %.4f', $ratioBang, $ratioAt);
});

runTest('generateSecurePassword(): customSymbols con Unicode o espacios lanza excepción', function (): void {
    assertThrows(fn () => generateSecurePassword(customSymbols: 'ñ$'), InvalidArgumentException::class, 'Esperaba excepción con Unicode');
    assertThrows(fn () => generateSecurePassword(customSymbols: '! @'), InvalidArgumentException::class, 'Esperaba excepción con espacio en customSymbols');
});

runTest('generateSecurePassword(): customSymbols inválido ignorado si useSymbols = false', function (): void {
    $password = generateSecurePassword(useSymbols: false, customSymbols: 'ñ ');
    assertTrue(strlen($password) === 16, 'La longitud debe ser 16');
    assertTrue((bool) preg_match('/^[0-9a-zA-Z]{16}$/', $password), 'Solo debe contener alfanuméricos');
});

echo PHP_EOL . sprintf('Resultado: %d pasaron, %d fallaron.', $passed, $failed) . PHP_EOL;

exit($failed > 0 ? 1 : 0);
