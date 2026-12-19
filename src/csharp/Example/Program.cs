using SecurePasswords;

string password = PasswordGenerator.GenerateSecurePassword(
    length: 16,
    useNumbers: true,
    useLowercase: true,
    useUppercase: true,
    useSymbols: true,
    customSymbols: "!@#*_$%"
);

Console.WriteLine(password);
