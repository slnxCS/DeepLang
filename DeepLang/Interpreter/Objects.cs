using DeepLang.Objects.Environments;
using DeepLang.Lexer;
using DeepLang.Parser.AST;
using DeepLang.Interpreter;
using DeepLang.Interpreter.DLException;

namespace DeepLang.Objects;
public abstract class DLObject
{
    public virtual bool Equals(TokenType type) => throw new OperationException(ToString(), "==");

    public virtual DLObject Convert(TypeObject type) => throw new ConvertException(type.TypeName, ToString());
    public virtual void Equate(DLObject right) => throw new OperationException(ToString(), "=");

    public virtual void PlusEquate(DLObject right) => throw new OperationException(ToString(), "+=");

    public virtual void MinusEquate(DLObject right) => throw new OperationException(ToString(), "-=");

    public virtual void DivideEquate(DLObject right) => throw new OperationException(ToString(), "/=");
    public virtual void MultiplyEquate(DLObject right) => throw new OperationException(ToString(), "*=");
    public virtual object TryGetValue() => throw new Exception(@$"cannot get value from ""{this}""");

    public virtual void TrySetValue(DLObject value) => throw new Exception(@$"cannot set the value of ""{this}""");

    public virtual bool Equals(DLObject right) => throw new OperationException(ToString(), "==");

    public bool NotEquals(DLObject right) => !Equals(right);

    public virtual bool Less(DLObject right) => throw new OperationException(ToString(), ">");

    public bool Greater(DLObject right) => !Less(right) && !Equals(right);

    public bool GreaterOrEquals(DLObject right) => !Less(right);

    public bool LessOrEquals(DLObject right) => !Greater(right);

    public override string ToString() => "DeepLang object";
    public virtual bool IsArray => false;

    public T Consume<T>(DLObject right) where T : DLObject => 
        right as T ?? throw new ConvertException(right.ToString(), ToString());

    public bool Is<T>(DLObject right, out T? value) where T : DLObject
    {
        if (right is T _v)
        {
            value = _v;
            return true;
        }
        else 
        {
            value = null;
            return false;
        }
    }
        
}

public class StopObject : DLObject
{
    public string Value;

    public StopObject(string value)
    {
        Value = value;
    }
}

public class NumberObject : DLObject
{
    public double Value;

    public override DLObject Convert(TypeObject type)
    {
        return type.TypeName switch
        {
            "num" => this,
            "string" => new StringObject(Value.ToString()),
            "bool" => new BoolObject(Value > 0),
            _ => throw new ConvertException(ToString(), type.TypeName)
        };
    }

    public NumberObject(double value) => Value = value;

    public override bool Less(DLObject right) => Value < Consume<NumberObject>(right).Value;

    public override string ToString() => "num";

    public override object TryGetValue() => Value;

    public override void TrySetValue(DLObject value) => Equate(value);

    public override bool Equals(TokenType type) => type == TokenType.NumExpression;

    public override bool Equals(DLObject right) => Consume<NumberObject>(right).Value == Value;

    public override void Equate(DLObject right) => Value = Consume<NumberObject>(right).Value;

    public override void PlusEquate(DLObject right) => Value += Consume<NumberObject>(right).Value;

    public override void MinusEquate(DLObject right) => Value -= Consume<NumberObject>(right).Value;

    public override void DivideEquate(DLObject right) => Value /= Consume<NumberObject>(right).Value;

    public override void MultiplyEquate(DLObject right) => Value *= Consume<NumberObject>(right).Value;
}

public class ArrayObject : DLObject
{
    public TypeObject? ArrayType {get; private set; }
    public DLObject[] Value {get; private set;}

    public override bool IsArray => true;

    public ArrayObject(DLObject[] value, TypeObject? arrayType)
    {
        Value = value;
        ArrayType = arrayType;
    }

    public override DLObject Convert(TypeObject type)
    {
        if (type.TypeName == ArrayType?.TypeName) return this;
        throw new ConvertException(ToString(), type.TypeName);
    }

    public override bool Equals(TokenType type)
    {
        if (ArrayType == null) return true;
        return ArrayType.Type == type;
    }

    public override void PlusEquate(DLObject right)
    {
        if (ArrayType != null && right.ToString() != ArrayType.TypeName.Replace("[]", "")) 
            throw new ConvertException(ArrayType.TypeName.Replace("[]", ""), right.ToString());
        var newList = Value.ToList();
        newList.Add(right);
        Value = newList.ToArray();
    }

    public override bool Equals(DLObject right)
    {
        var rarray = Consume<ArrayObject>(right);
        if (Value.Length != rarray.Value.Length) return false;

        for (int i = 0; i < Value.Length; i++)
        {
            if (!Value[i].Equals(rarray.Value[i])) return false;
        }
        return true;
    }

    public override string ToString() => ArrayType?.TypeName ?? "EmptyArray";

    public override void Equate(DLObject right)
    {
        var rarray = Consume<ArrayObject>(right);
        if (ArrayType != null && rarray.ArrayType?.TypeName != ArrayType.TypeName) 
            throw new ConvertException(rarray.ArrayType.TypeName, ToString());
        if (ArrayType == null) ArrayType = rarray.ArrayType;
        Value = rarray.Value;
    }

    public override object TryGetValue() => Value;

    public override void TrySetValue(DLObject value) => Equate(value);
}

public class StringObject : DLObject
{
    public string Value;

    public StringObject(string value)
    {
        Value = value;
    }

    public override DLObject Convert(TypeObject type)
    {
        try 
        {
            return type.TypeName switch
            {
                "num" => new NumberObject(double.Parse(Value.Replace('.', ','))),
                "string" => this,
                _ => throw new ConvertException(ToString(), type.TypeName)
            };
        }
        catch (FormatException)
        {
            throw new Exception($"Cannot convert from string '{Value}' to number");   
        }
    }
    public override string ToString() => "string";
    public override object TryGetValue() => Value;
    public override void TrySetValue(DLObject value) => Equate(value);
    public override bool Equals(DLObject right) => Value == Consume<StringObject>(right).Value;
    public override void PlusEquate(DLObject right) => Value += Consume<StringObject>(right).Value;
    public override bool Equals(TokenType type) => type == TokenType.StringExpression;
    public override void Equate(DLObject right) => Value = Consume<StringObject>(right).Value;
}

public class BoolObject : DLObject
{
    public bool Value;

    public BoolObject(bool value) => Value = value;

    public override DLObject Convert(TypeObject type)
    {
        return type.TypeName switch
        {
            "string" => new StringObject(Value.ToString().ToLower()),
            "num" => new NumberObject(Value == true? 1 : 0),
            "bool" => this,
            _ => throw new ConvertException(ToString(), type.TypeName)
        };
    }

    public override bool Equals(TokenType type) => type == TokenType.BoolExpression;

    public override string ToString() => "bool";

    public override bool Equals(DLObject right) => Value == Consume<BoolObject>(right).Value;

    public override void Equate(DLObject right) => Value = Consume<BoolObject>(right).Value;

    public override object TryGetValue() => Value;

    public override void TrySetValue(DLObject value) => Equate(value);
}

public class VoidObject : DLObject
{
    public override string ToString() => "void";

    public override bool Equals(TokenType type) => type == TokenType.VoidExpression;
}

public class TypeObject : DLObject
{
    public string TypeName;
    public TokenType Type;

    public TypeObject(string typeName, TokenType type)
    {
        TypeName = typeName;
        Type = type;
    }

    public override bool Equals(TokenType type) => type == TokenType.TypeExpression;
    public override string ToString() => "type";
}

public abstract class FunctionObject : DLObject
{
    public abstract string Name { get; }
    public abstract FunctionParameter[] Parameters { get; }
    public abstract TokenType ReturnType { get; }
    public override bool Equals(TokenType type) => type == TokenType.FuncExpression;
    public override string ToString() => "function";
    public abstract ExecResult Invoke(Interpreter.Interpreter interpreter, DLObject[] args);
}

public class ThrowObject : DLObject { }

public sealed class UserFunctionObject : FunctionObject
{
    public FunctionDeclaration Decl { get; }
    public DLEnvironment Closure { get; }

    public UserFunctionObject(FunctionDeclaration decl, DLEnvironment closure)
    {
        Decl = decl;
        Closure = closure;
    }

    public override string Name => Decl.FuncName;
    public override FunctionParameter[] Parameters => Decl.Parameters;
    public override TokenType ReturnType => Decl.ReturnType;

    public override ExecResult Invoke(Interpreter.Interpreter interpreter, DLObject[] args)
        => interpreter.ExecuteUserFunction(this, args);
}

public sealed class NativeFunctionObject : FunctionObject
{
    public override string Name { get; }
    public override FunctionParameter[] Parameters { get; }
    public override TokenType ReturnType { get; }

    public Func<Interpreter.Interpreter, DLObject[], DLObject> body {get; private set;}

    public NativeFunctionObject(
        string name,
        TokenType returnType,
        FunctionParameter[] parameters,
        Func<Interpreter.Interpreter, DLObject[], DLObject> body)
    {
        Name = name;
        ReturnType = returnType;
        Parameters = parameters;
        this.body = body;
    }

    public override ExecResult Invoke(Interpreter.Interpreter interpreter, DLObject[] args)
        => interpreter.ExecuteBuiltInFunction(this, args);
}

public static class Native
{
    public static FunctionParameter Param(string name, TokenType type, bool isArray = false)
        => new FunctionParameter(isArray, type, name);

    public static FunctionParameter ArrayParam(string name)
        => new FunctionParameter(true, TokenType.NULL, name);

    public static NativeFunctionObject Func(
        string name,
        TokenType returnType,
        FunctionParameter[] parameters,
        Func<Interpreter.Interpreter, DLObject[], DLObject> body)
        => new NativeFunctionObject(name, returnType, parameters, body);
}
