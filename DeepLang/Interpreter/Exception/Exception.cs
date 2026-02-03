namespace DeepLang.Interpreter.DLException;

public class ConvertException : Exception
{
    public override string Message => @$"Cannot convert from ""{From}"" to ""{To}""";

    private string From;
    private string To;

    public ConvertException(string from, string to)
    {
        From = from;
        To = to;
    }
}

public class OperationException : Exception
{
    public override string Message => @$"Cannot use {Operation} on a ""{Object}""";

    private string Operation;

    private string Object;

    public OperationException(string _object, string operation)
    {
        Object = _object;
        Operation = operation;
    }
}

public class DeepLangException : Exception
{
    public readonly string ExceptionMessage;

    public override string Message => ExceptionMessage;

    public DeepLangException(string message)
    {
        ExceptionMessage = message;
    }
}