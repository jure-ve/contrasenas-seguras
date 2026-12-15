<?php

declare(strict_types=1);

require_once __DIR__ . '/password_generator.php';

$password = generateSecurePassword(
    length: 16,
    useNumbers: true,
    useLowercase: true,
    useUppercase: true,
    useSymbols: true,
    customSymbols: '!@#*_$%'
);

echo $password . PHP_EOL;
