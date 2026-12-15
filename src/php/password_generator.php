<?php

declare(strict_types=1);

function getUnbiasedIndex(int $max): int
{
    if ($max < 1 || $max > 256) {
        throw new InvalidArgumentException(
            'The maximum must be between 1 and 256.'
        );
    }

    $limit = intdiv(256, $max) * $max;

    do {
        $value = ord(random_bytes(1));
    } while ($value >= $limit);

    return $value % $max;
}

function secureShuffle(array &$items): void
{
    $count = count($items);

    if ($count > 256) {
        throw new InvalidArgumentException(
            'Cannot shuffle more than 256 items with single-byte sampling.'
        );
    }

    $items = array_values($items);

    for ($i = $count - 1; $i > 0; $i--) {
        $j = getUnbiasedIndex($i + 1);

        [$items[$i], $items[$j]] = [
            $items[$j],
            $items[$i],
        ];
    }
}

function generateSecurePassword(
    int $length = 16,
    bool $useNumbers = true,
    bool $useLowercase = true,
    bool $useUppercase = true,
    bool $useSymbols = true,
    bool $useSpaces = false,
    string $customSymbols = ''
): string {
    if ($length < 8 || $length > 256) {
        throw new InvalidArgumentException(
            'Password length must be between 8 and 256.'
        );
    }

    $numbers = '0123456789';
    $lowercase = 'abcdefghijklmnopqrstuvwxyz';
    $uppercase = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ';

    $categories = [];

    if ($useNumbers) {
        $categories[] = $numbers;
    }

    if ($useLowercase) {
        $categories[] = $lowercase;
    }

    if ($useUppercase) {
        $categories[] = $uppercase;
    }

    if ($useSymbols) {
        $symbols = $customSymbols !== ''
            ? $customSymbols
            : '!@#$%^&*()-_=+[]{}|;:,.<>?/~`';

        if (preg_match('/[^\x21-\x7E]/', $symbols)) {
            throw new InvalidArgumentException(
                'Only printable ASCII symbols without spaces are supported.'
            );
        }

        $categories[] = count_chars($symbols, 3);
    }

    if ($useSpaces) {
        $categories[] = ' ';
    }

    if ($categories === []) {
        throw new InvalidArgumentException(
            'At least one character category must be enabled.'
        );
    }

    $pool = array_values(
        array_unique(
            str_split(implode('', $categories))
        )
    );

    $poolSize = count($pool);
    $password = [];

    foreach ($categories as $category) {
        $password[] = $category[
            getUnbiasedIndex(strlen($category))
        ];
    }

    while (count($password) < $length) {
        $password[] = $pool[
            getUnbiasedIndex($poolSize)
        ];
    }

    secureShuffle($password);

    return implode('', $password);
}
