using DeepLang.Objects;

namespace DeepLang.Lexer;

public enum TokenType
{
    NULL,
    String,
    Number,
    Identifer,
    TrueKw,
    FalseKw,
    New,
    Auto,

    Return,
    Break,
    Continue,


    Throw,
    Try,
    Catch,

    StringExpression,
    NumExpression,
    BoolExpression,
    FuncExpression,
    VoidExpression,
    TypeExpression,
    If,
    Else,
    ElseIf,
    While,
    For,
    Equate,
    Equals,
    NotEquals,
    SetType,
    Semicolon,
    ExclamationMark,
    OpenParenthesis,
    CloseParenthesis,
    OpenSquareBracket,
    CloseSquareBracket,
    LessThan,
    BiggerThan,
    LessOrEquals,
    BiggerOrEquals,
    LeftAngleBrackets,
    RigthAngleBrackets,
    And,
    Or,
    Quote,
    Appeal,
    UseMakro,
    Dot,
    Comma,
    Asterisk,
    Slash,
    Plus,
    Minus,
    PlusEquate,
    MinusEquate,
    DivideEquate,
    MultiplyEquate,

    Decrement,
    Increment,

    Arrow,
    LeftCurlyBrace,
    RigthCurlyBrace,
    Using,
    EOF,
}

public static class Lists
{
    public static readonly Dictionary<string, TokenType> Symbols = new Dictionary<string, TokenType>()
    {
        {"+", TokenType.Plus},
        {"-", TokenType.Minus},
        {"/", TokenType.Slash},
        {"*", TokenType.Asterisk},
        {"+=", TokenType.PlusEquate},
        {"-=", TokenType.MinusEquate},
        {"/=", TokenType.DivideEquate},
        {"*=", TokenType.MultiplyEquate},
        {".", TokenType.Dot},
        {",", TokenType.Comma},
        {"#", TokenType.UseMakro},
        {":", TokenType.SetType},
        {"::", TokenType.Appeal},
        {">", TokenType.BiggerThan},
        {"<", TokenType.LessThan},
        {"<=", TokenType.LessOrEquals},
        {">=", TokenType.BiggerOrEquals},
        {">>", TokenType.LeftAngleBrackets},
        {"<<", TokenType.RigthAngleBrackets},
        {"(", TokenType.OpenParenthesis},
        {")", TokenType.CloseParenthesis},
        {"[", TokenType.OpenSquareBracket},
        {"]", TokenType.CloseSquareBracket},
        {"=", TokenType.Equate},
        {"==", TokenType.Equals},
        {";", TokenType.Semicolon},
        {"->", TokenType.Arrow},
        {"{", TokenType.LeftCurlyBrace},
        {"}", TokenType.RigthCurlyBrace},
        {"++", TokenType.Increment},
        {"--", TokenType.Decrement},
        {"!", TokenType.ExclamationMark},
        {"!=", TokenType.NotEquals},
        {"&&", TokenType.And},
        {"||", TokenType.Or}
    };

    public static readonly Dictionary<string, TokenType> KeyWords = new Dictionary<string, TokenType>()
    {
        {"new", TokenType.New},
        {"num", TokenType.NumExpression},
        {"string", TokenType.StringExpression},
        {"bool", TokenType.BoolExpression},
        {"func", TokenType.FuncExpression},
        {"using", TokenType.Using},
        {"return", TokenType.Return},
        {"false", TokenType.FalseKw},
        {"true", TokenType.TrueKw},
        {"void", TokenType.VoidExpression},
        {"auto", TokenType.Auto},
        {"if", TokenType.If},
        {"while", TokenType.While},
        {"for", TokenType.For},
        {"break", TokenType.Break},
        {"continue", TokenType.Continue},
        {"throw", TokenType.Throw},
        {"try", TokenType.Try},
        {"catch", TokenType.Catch},
        {"else", TokenType.Else},
    };

    public static readonly Dictionary<TokenType, TypeObject> Types = new()
    {
        {TokenType.NumExpression, new TypeObject("num", TokenType.NumExpression)},  
        {TokenType.StringExpression, new TypeObject("string", TokenType.StringExpression)},
        {TokenType.BoolExpression, new TypeObject("bool", TokenType.BoolExpression)}
    };

    public static Dictionary<string, TokenType> VarTypes = new Dictionary<string, TokenType>()
    {
        {"num", TokenType.NumExpression},
        {"string", TokenType.StringExpression},
        {"bool", TokenType.BoolExpression},
        {"func", TokenType.FuncExpression},
        {"void", TokenType.VoidExpression}
    };

    public static readonly List<TokenType> BinaryOperands = new List<TokenType>()
    {
        TokenType.PlusEquate,
        TokenType.MinusEquate,
        TokenType.DivideEquate,
        TokenType.MultiplyEquate,
        TokenType.Equate,
    };

    public static readonly List<TokenType> UnarySuffixOperands = new List<TokenType>()
    {
        TokenType.Decrement,
        TokenType.Increment,
        TokenType.Minus,
        TokenType.Plus,
        TokenType.ExclamationMark
    };

    public static readonly List<TokenType> UnaryPostfixOperands = new List<TokenType>()
    {
        TokenType.Decrement,
        TokenType.Increment,
    };

    public static readonly Dictionary<TokenType, string> UnaryPostfixOperandsStr = new Dictionary<TokenType, string>()
    {
        {TokenType.Decrement, "--"},
        {TokenType.Increment, "++"},
    };

    public static readonly List<string> BinaryBoolOperandsStr = new List<string>()
    {
        "==", "!=", ">", ">=", "<", "<="
    };

    public static readonly List<TokenType> BinaryBoolOperandsTt = new List<TokenType>()
    {
        TokenType.Equals,
        TokenType.NotEquals,
        TokenType.BiggerThan,
        TokenType.LessThan,
        TokenType.LessOrEquals,
        TokenType.BiggerOrEquals,
    };

    public static readonly List<TokenType> StopTypes = new List<TokenType>()
    {
        TokenType.Break, TokenType.Continue
    };

    public static readonly Dictionary<TokenType, string> Containers = new Dictionary<TokenType, string>()
    {
        {TokenType.While, "while"},
        {TokenType.If, "if"},
        {TokenType.For, "for"},
    };
}
