namespace DeepLang.Lexer; 

public class Lexer
{
    private string code;
    private int i;
    public int line {get; private set;}

    public Lexer(string code)
    {
        this.code = code;
        line = 1;
    }

    private List<Token> tokens = new List<Token>();

    public Token[] Tokenize()
    {
        tokens.Clear();
        i = 0;
        while (i < code.Length)
        {
            if (char.IsWhiteSpace(code[i]) || code[i] == '\n') 
            {
                skipWhiteSpaces();
                continue;
            }
            if (code[i] == '#' && i + 1 < code.Length && code[i + 1] == '#')
            {
                skipUserLengthComment();
                continue;
            }
            if (code[i] == '#') 
            {
                skipLineComment();
                continue;
            }
            if (char.IsDigit(code[i])) tokens.Add(getNumber());
            else if (char.IsLetter(code[i]) || code[i] == '_') tokens.Add(getString());
            else if (code[i] == '"' || code[i] == '\'') tokens.Add(addString(code[i]));
            else
            {
                tokens.Add(getSymbol());
            }
        }

        tokens.Add(new Token("", TokenType.EOF, line, code.Length - 1));

        return tokens.ToArray();
    }

    private void skipLineComment()
    {
        while (i < code.Length && code[i] != '\n') Advance();
        line++;
    }

    private void skipUserLengthComment()
    {
        Advance();
        Advance();

        while (i + 1 < code.Length && !(code[i] == '#' && code[i + 1] == '#'))
            Advance();

        if (i + 1 >= code.Length)
            throw new Exception("The comment was not finished");

        Advance();
        Advance();
    }



    private string getText(Func<bool> condition)
    {
        string text = "";
        while (i < code.Length && condition.Invoke())
        {
            if (char.IsWhiteSpace(code[i]))
            {
                Advance();
                continue;
            }
            text += code[i];
            Advance();
        }
        return text;
    }

    private Token addString(char quote)
    {
        string text = "";
        int start = i;
        Advance();

        while(i < code.Length && code[i] != quote)
        {
            if (i + 1 < code.Length && code[i] == '\\' && (code[i + 1] == '\'' || code[i + 1] == '"'))
            {
                Advance();
                text += code[i];
                Advance();
                continue;
            }
            text += code[i];
            Advance();
        }
        if (i == code.Length && code[i-1] != quote) 
        {
            throw new Exception($"The double quotes were not finished");
        }

        Advance();
        return new Token(text, TokenType.String, line, start);
    }

    private void skipWhiteSpaces()
    {
        while (i < code.Length && (char.IsWhiteSpace(code[i]) || code[i] == '\n')) 
        {
            if (code[i] == '\n') line++;
            Advance();
        }
    }

    private Token getSymbol()
    {
        int start = i;

        int maxLen = 2;

        string? matched = null;
        TokenType matchedType = TokenType.NULL;

        int maxCheck = Math.Min(maxLen, code.Length - i);

        for (int len = maxCheck; len > 0; len--)
        {
            string candidate = code.Substring(i, len);

            if (Lists.Symbols.TryGetValue(candidate, out var type))
            {
                matched = candidate;
                matchedType = type;
                break;
            }
        }

        if (matched == null)
        {
            char c = code[i];
            Advance();
            return new Token(c.ToString(), TokenType.NULL, line, start);
        }

        for (int k = 0; k < matched.Length; k++)
            Advance();

        return new Token(matched, matchedType, line, start);
    }


    private TokenType getType(string symbol)
    {   
        if (!Lists.Symbols.ContainsKey(symbol)) return TokenType.NULL;
        return Lists.Symbols[symbol];
    }

    private Token getString()
    {
        int start = i;
        string text = getText(() => char.IsLetterOrDigit(code[i]) || code[i] == '_');
        if (!Lists.KeyWords.ContainsKey(text)) return new Token(text, TokenType.Identifer, line, start);
        TokenType type = Lists.KeyWords[text];
        return new Token(text, type, line, start);
    }

    private Token getNumber()
    {
        int start = i;
        var num = getText(() => char.IsDigit(code[i]) || code[i] == '.');
        if (num.EndsWith('.')) throw new Exception("Decimal part expected");
        return new Token(num, TokenType.Number, line, start);
    }

    private bool isSymbol()
    {
        return !char.IsLetterOrDigit(code[i]) && !char.IsWhiteSpace(code[i]) && code[i] != '_' && code[i] != '"' && code[i] != '\'';
    }

    private void Advance() => i++;
}
