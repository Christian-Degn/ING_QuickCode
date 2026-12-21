namespace QuickCode.Core;

public sealed record Classification(
    string Code = "",
    string Number = "",
    string IdDescription = "")
{
    private string _code = NormalizeCode(Code);
    private string _number = NormalizeNumber(Number);

    public string Code
    {
        get => _code;
        init => _code = NormalizeCode(value);
    }

    public string Number
    {
        get => _number;
        init => _number = NormalizeNumber(value);
    }

    public string CodeDescription => Descriptions.GetValueOrDefault(Code, "");
    public bool UnknownCode => Code.Length > 0 && !Descriptions.ContainsKey(Code);

    private static readonly Dictionary<string, string> Descriptions = LoadDescriptions();

    private static Dictionary<string, string> LoadDescriptions()
    {
        using var stream = typeof(Classification).Assembly.GetManifestResourceStream("BIMTypeCode2022DK.tsv")!;
        using var reader = new StreamReader(stream);
        var result = new Dictionary<string, string>();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split((char)9);
            result.Add(parts[0], parts[1]);
        }
        return result;
    }

    public string Id => Code.Length == 0 || Number.Length == 0 ? "" : Code + Number;

    public string Name
    {
        get
        {
            var id = Id;
            return id.Length == 0 || IdDescription.Length == 0
                ? id + IdDescription
                : $"{id} {IdDescription}";
        }
    }

    public Classification Edit(string field, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value = value.Trim();

        return field switch
        {
            nameof(Code) => this with { Code = value },
            nameof(Number) => this with { Number = value },
            nameof(IdDescription) => this with { IdDescription = value },
            nameof(Id) => EditId(value),
            nameof(Name) => EditName(value),
            _ => throw new ArgumentException($"Unknown classification field '{field}'.", nameof(field)),
        };
    }

    private Classification EditId(string value)
    {
        if (value.Length == 0)
            return this with { Code = "", Number = "" };

        if (value.Length != 6 || !value.All(char.IsAsciiDigit))
            throw new ArgumentException("The type ID must be six digits.", nameof(value));

        return this with { Code = value[..3], Number = value[3..] };
    }

    private Classification EditName(string value)
    {
        if (value.Length == 0)
            return EditId("") with { IdDescription = "" };

        if (value == Name)
            return this;

        if (!char.IsDigit(value[0]))
            return this with { IdDescription = value };

        var separator = 0;
        while (separator < value.Length && !char.IsWhiteSpace(value[separator]))
            separator++;

        var description = value[separator..].TrimStart();
        return EditId(value[..separator]) with { IdDescription = description };
    }

    private static string NormalizeCode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value = value.Trim();
        if (value.Length != 0 && (value.Length != 3 || !value.All(char.IsAsciiDigit)))
            throw new ArgumentException("The type code must be three digits.", nameof(value));

        return value;
    }

    private static string NormalizeNumber(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        value = value.Trim();
        if (value.Length == 0)
            return value;

        if (value.Length > 3 || !value.All(char.IsAsciiDigit))
            throw new ArgumentException("The type number must be one to three digits.", nameof(value));

        return value.PadLeft(3, '0');
    }
}
