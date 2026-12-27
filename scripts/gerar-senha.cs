// Gera uma senha aleatória para os arquivos de configuração.
// Uso: dotnet run scripts/gerar-senha.cs [tamanho]
#:property PublishAot=false
using System.Security.Cryptography;

const int tamanhoPadrao = 48;
const int tamanhoMinimo = 8;

// Só letras e números: valem na connection string, no .env e no YAML sem precisar de aspas.
const string caracteres = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

var tamanho = tamanhoPadrao;
if (args.Length > 0 && (!int.TryParse(args[0], out tamanho) || tamanho < tamanhoMinimo))
{
    Console.Error.WriteLine($"Informe um tamanho a partir de {tamanhoMinimo}. Exemplo: dotnet run scripts/gerar-senha.cs 48");
    return 1;
}

Console.WriteLine(RandomNumberGenerator.GetString(caracteres, tamanho));
return 0;
