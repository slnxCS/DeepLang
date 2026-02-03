using DeepLang.Lexer;

namespace DeepLang.Parser.AST;
public abstract class ASTNode {}
public abstract class Statement : ASTNode{}
public abstract class Expression : ASTNode {}

public sealed class StatementExpression : Statement
{
    public readonly Expression Expression;

    public StatementExpression(Expression expression)
    {
        Expression = expression;
    }
}

public class FunctionDeclaration : Statement
{
    public readonly string FuncName;
    public readonly FunctionParameter[] Parameters;
    public readonly BlockStatement Statements;
    public readonly TokenType ReturnType;

    public FunctionDeclaration(BlockStatement statements, FunctionParameter[] parameter, string funcName, TokenType returnType)
    {
        Statements = statements;
        Parameters = parameter;
        FuncName = funcName;
        ReturnType = returnType;
    }
}

public class FunctionParameter
{
    public string Name;
    public TokenType Type;
    public bool isArray;

    public FunctionParameter(bool isArray, TokenType type, string name)
    {
        this.isArray = isArray;
        Type = type;
        Name = name;
    }
}

public class ReturnStatement : StopStatement
{
    public readonly Expression Value;

    public ReturnStatement(Expression value)
    {
        Value = value;
    }
}

public class ThrowStatement : StopStatement
{
    public readonly Expression Message;

    public ThrowStatement(Expression message)
    {
        Message = message;
    }
}

public class TryCatchStatement : Statement
{
    public readonly string? MessageVarDeclaration;
    public readonly BlockStatement TryBlock;
    public readonly BlockStatement CatchBlock;

    public TryCatchStatement(BlockStatement catchBlock, BlockStatement tryBlock, string? varName)
    {
        CatchBlock = catchBlock;
        TryBlock = tryBlock;
        MessageVarDeclaration = varName;
    }
}

public class StopStatement : Statement {}

public class BreakStatement : StopStatement {}

public class ContinueStatement : StopStatement {}


public sealed class IfStatement : Statement
{
    public readonly IfClause If;
    public readonly IfClause[] ElseIfs;
    public readonly IfClause? ElseBlock;

    public IfStatement(IfClause ifClause, IfClause[] elseIfs, BlockStatement? elseBlock)
    {
        If = ifClause;
        ElseIfs = elseIfs;
        ElseBlock = new IfClause(new BoolExpression(true), elseBlock ?? new BlockStatement(Array.Empty<Statement>()));
    }
}

public sealed class IfClause
{
    public Expression Condition { get; }
    public BlockStatement Block { get; }

    public IfClause(Expression condition, BlockStatement block)
    {
        Condition = condition;
        Block = block;
    }
}


public class VoidStatement : Statement { } 

public class WhileStatement : Statement
{
    public readonly Expression Condition;
    public readonly BlockStatement Block;

    public WhileStatement(BlockStatement block, Expression condition)
    {
        Block = block;
        Condition = condition;
    }
}

public class ForStatement : Statement
{
    public readonly Statement? StartStatement;
    public readonly Expression? Condition;
    public readonly Statement? StepStatement;
    public readonly BlockStatement? Block;

    public ForStatement(Statement? stepStatement, Expression? condition, Statement? startStatement, BlockStatement? block)
    {
        StepStatement = stepStatement;
        Condition = condition;
        StartStatement = startStatement;
        Block = block;
    }
}

public class VoidExpression : Expression {}

public class BlockStatement : Statement
{
    public readonly Statement[] Statements;

    public BlockStatement(Statement[] statements)
    {
        Statements = statements;
    }
}

public class FunctionExpression : Expression
{
    public readonly NameExpression FuncName;
    
    public readonly Expression[] Arguments;

    public FunctionExpression(NameExpression funcName, Expression[] arguments)
    {
        FuncName = funcName;
        Arguments = arguments;
    }
}

public class VarDeclaration : Statement
{
    public readonly string VarName;
    public readonly Expression Value;
    public readonly TokenType Type;
    public VarDeclaration(string name, Expression value, TokenType type)
    {
        VarName = name;
        Value = value;
        Type = type;
    }
}

public class ArrayDeclaration : Statement
{
    public readonly VarDeclaration Var;
    public readonly int Length;

    public ArrayDeclaration(int length, VarDeclaration var)
    {
        Length = length;
        Var = var;
    }
}

public class ArrayGetExpression : Expression
{
    public readonly NameExpression ArrayName;
    public readonly Expression Index;

    public ArrayGetExpression(Expression index, NameExpression arrayName)
    {
        Index = index;
        ArrayName = arrayName;
    }
}

public class ArrayAssignmentStatement : AssignmentStatement
{
    public readonly Expression Index;
    public ArrayAssignmentStatement(TokenType operation, Expression rigth, IdentiferExpression id, Expression index) : base(operation, rigth, id)
    {
        Index = index;
    }
}

public class ArrayExpression : Expression
{
    public readonly Expression[] Expressions;
    public readonly bool IsEmpty;

    public ArrayExpression(Expression[] expressions, bool isEmpty)
    {
        Expressions = expressions;
        IsEmpty = isEmpty;
    }
}

public class AssignmentStatement : Statement
{
    public readonly IdentiferExpression Target;
    public readonly Expression Rigth;
    public TokenType Operation;

    public AssignmentStatement(TokenType operation, Expression rigth, IdentiferExpression target)
    {
        Operation = operation;
        Rigth = rigth;
        Target = target;
    }
}

public class NumberExpression : Expression
{
    public readonly double Value;
    public NumberExpression(double value) => Value = value;
}

public class StringExpression : Expression
{
    public readonly string Value;

    public StringExpression(string value) => Value = value;
}

public class BoolExpression : Expression
{
    public readonly bool Value;

    public BoolExpression(bool value)
    {
        Value = value;
    }
}

public class NameExpression : Expression
{
    public readonly string Name;

    public NameExpression(string name)
    {
        Name = name;
    }
}

public class NullExpression : Expression {}

public class QualifiedNameExpression : NameExpression
{
    public IReadOnlyList<string> Parts;

    public QualifiedNameExpression(List<string> parts) : base(string.Join("::", parts))
    {
        Parts = parts;
    }
}

public class IdentiferExpression : NameExpression
{
    public IdentiferExpression(string name) : base(name) {}
}

public class KeyWordExpression : IdentiferExpression
{
    public KeyWordExpression(string name) : base(name) {}
}

public class BinaryExpression : Expression
{
    public readonly Expression Left;
    public readonly Expression Right;
    public readonly string Operation;

    public BinaryExpression(string operation, Expression right, Expression left)
    {
        Operation = operation;
        Right = right;
        Left = left;
    }
}

public class UnaryExpression : Expression
{
    public readonly Expression Target;
    public readonly string Operation;
    public readonly bool IsPostfix;

    public UnaryExpression(string operation, Expression target, bool isPostfix)
    {
        Operation = operation;
        Target = target;
        IsPostfix = isPostfix;
    }
}