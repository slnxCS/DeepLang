namespace DeepLang.Lexer;

public sealed class Token
{
    public string Lexeme {get;}
    public int Line {get;}
    public int Column {get;}

    public TokenType Type;

    public Token(string lexeme, TokenType type, int line, int column)
    {
        Type = type;
        Lexeme = lexeme;
        Line = line;
        Column = column;
    }

    public override string ToString()
    {
        return $"[TYPE:\"{Type}\"]; [LEXEME:\"{Lexeme}\"]; [LINE:\"{Line}\"]; [COLUMN:\"{Column}\"]";
    }
}
