using DeepLang.Objects;
using DeepLang.Objects.Environments;
using DeepLang.Lexer;
using DeepLang.Parser.AST;
using DeepLang.Interpreter.DLException;

namespace DeepLang.Interpreter;

public enum FlowKind
{
    None,
    Return,
    Break,
    Continue,
}

public sealed class ExecResult
{
    public static readonly ExecResult None = new ExecResult(FlowKind.None, null);

    public FlowKind Kind { get; }
    public DLObject? ReturnValue { get; }

    private ExecResult(FlowKind kind, DLObject? returnValue)
    {
        Kind = kind;
        ReturnValue = returnValue;
    }

    public static ExecResult Return(DLObject? value)
        => new ExecResult(FlowKind.Return, value);

    public static ExecResult Break()
        => new ExecResult(FlowKind.Break, null);

    public static ExecResult Continue()
       => new ExecResult(FlowKind.Continue, null);
}


public sealed class Interpreter
{
    private readonly DLEnvironment global = new(DLEnvironment.EnvironmentType.Global);
    private DLEnvironment environment;
    private FunctionObject? MainFunction;
    private List<string> ExecuteFunctions = new(); 
    public ExecResult ExecuteBuiltInFunction(NativeFunctionObject fn, DLObject[] args)
    {
        var str = @$"{fn.Name}(";
        for (int i = 0; i < fn.Parameters.Length; i++)
        {
            if (fn.Parameters[i].Type == TokenType.NULL && fn.Parameters[i].isArray) str += "array";
            else str += @$"{fn.Parameters[i].Name} : {Lists.Types[fn.Parameters[i].Type].TypeName}";
            if (fn.Parameters[i].isArray) str += "[]";
            if (i + 1 != fn.Parameters.Length) str += ", ";
        }
        str += ')';

        ExecuteFunctions.Add(str);

        var result = fn.body(this, args);

        ExecuteFunctions.Remove(str);

        return ExecResult.Return(result);
    }

    public ExecResult ExecuteUserFunction(UserFunctionObject fn, DLObject[] args)
    {
        var decl = fn.Decl;

        var newEnv = new DLEnvironment(DLEnvironment.EnvironmentType.Function, fn.Closure);

        for (int i = 0; i < args.Length; i++)
        {
            newEnv.Define(decl.Parameters[i].Name, args[i]);
        }

        var oldEnv = environment;
        environment = newEnv;

        try
        {
            var str = @$"{fn.Name}(";
            for (int i = 0; i < fn.Parameters.Length; i++)
            {
                str += @$"{fn.Parameters[i].Name} : {Lists.Types[fn.Parameters[i].Type].TypeName}";
                if (fn.Parameters[i].isArray) str += "[]";
                if (i + 1 != fn.Parameters.Length) str += ", ";
            }
            str += ')';
            ExecuteFunctions.Add(str);
            var res = ExecuteStatements(decl.Statements.Statements);
            if (decl.ReturnType == TokenType.VoidExpression)
            {
                ExecuteFunctions.Remove(fn.Name);
                return ExecResult.None;
            }

            if (res.Kind != FlowKind.Return)
                throw new Exception("A non-void function must return a value.");

            ExecuteFunctions.Remove(fn.Name);
            return ExecResult.Return(res.ReturnValue ?? new VoidObject());
        }
        finally
        {
            environment = oldEnv;
        }
    }


    public Interpreter()
    {
        environment = global;
        InitBuiltIn();
    }

    public void Interpret(Statement[] stmnts, string[]? args)
    {
        var top = ExecuteStatements(stmnts);
        if (top.Kind != FlowKind.None)
            throw new Exception("Control flow at top-level is not allowed");

        if (MainFunction == null)
            throw new Exception("The program entry point was not found");

        ExecResult? result = null;
        try 
        {
            if (MainFunction.Parameters.Length == 0) 
            {
                result = ExecuteFunction(new FunctionExpression(
                    new NameExpression("main"),
                    Array.Empty<Expression>()
                ));
            }
            else if (args != null)
            {
                var objectArgs = new List<StringExpression>();
                foreach(var arg in args)
                    objectArgs.Add(new StringExpression(arg));
                var array = new ArrayExpression(objectArgs.ToArray(), false);
                result = ExecuteFunction(new FunctionExpression(
                    new NameExpression("main"),
                    new []{array}
                ));
            }
            else
            {
               result = ExecuteFunction(new FunctionExpression(
                    new NameExpression("main"),
                    new[] {new ArrayExpression(Array.Empty<Expression>(), true)}
                )); 
            }
            if (result.ReturnValue is NumberObject numRes && numRes.Value != 0)
            Console.WriteLine("Program was finished with code " + numRes.Value);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Unhandled exception: " + ex.Message);
            for (int i = ExecuteFunctions.Count - 1; i >= 0 ; i--)
            {
                Console.WriteLine("   At " + ExecuteFunctions[i]);
            }
        }
    }

    private T checkOn<T>(DLObject current) where T : DLObject => 
        current as T ?? throw new ConvertException(current.ToString(), typeof(T).ToString());

    private T checkOn<T>(Expression current) where T : Expression => 
        current as T ?? throw new ConvertException(current.ToString() ?? "undefined", typeof(T).ToString());

    private void InitBuiltIn()
    {
        global.Define("print", Native.Func(
            "print",
            TokenType.VoidExpression,
            new[] { Native.Param("text", TokenType.StringExpression) },
            (intr, args) =>
            {
                Console.WriteLine(((StringObject)args[0]).Value);
                return new VoidObject();
            }
        ));

        global.Define("print", Native.Func(
            "print",
            TokenType.VoidExpression,
            new[] { Native.Param("text", TokenType.StringExpression, true) },
            (intr, args) =>
            {
                var array = args[0] as ArrayObject ?? throw new Exception("доделать");
                foreach (var text in array.Value)
                {
                    var str = text as StringObject;
                    Console.WriteLine(str?.Value);
                }
                return new VoidObject();
            }
        ));

        global.Define("print", Native.Func(
            "print",
            TokenType.VoidExpression,
            new[] { Native.Param("number", TokenType.NumExpression) },
            (intr, args) =>
            {
                Console.WriteLine((args[0] as NumberObject)?.Value);
                return new VoidObject();
            }
        ));

        global.Define("read", Native.Func(
            "read",
            TokenType.StringExpression,
            Array.Empty<FunctionParameter>(),
            (intr, args) =>
            {
                var s = Console.ReadLine() ?? "";
                return new StringObject(s);
            }
        ));

        global.Define("read", Native.Func(
            "read",
            TokenType.StringExpression,
            new[] { Native.Param("text", TokenType.StringExpression, false)},
            (intr, args) =>
            {
                Console.WriteLine((args[0] as StringObject)?.Value);
                var s = Console.ReadLine() ?? "";
                return new StringObject(s);
            }
        ));

        global.Define("console::clear", Native.Func(
            "console::clear",
            TokenType.VoidExpression,
            Array.Empty<FunctionParameter>(),
            (intr, args) =>
            {
                Console.Clear();
                return new VoidObject();
            }
        ));

        global.Define("lenof", Native.Func(
            "lenof", TokenType.NumExpression,
            new [] {Native.ArrayParam("array")},
            (intr, args) =>
            {
                return new NumberObject(((ArrayObject)args[0]).Value.Length);
            }
        ));

        global.Define("isempty", Native.Func(
            "isempty", TokenType.NumExpression,
            new [] {Native.ArrayParam("array")},
            (intr, args) =>
            {
                return new BoolObject((args[0] as ArrayObject)?.Value.Length == 0);
            }
        ));
    }


    private ExecResult Execute(Statement statement)
    {
        var result = ExecResult.None;
        switch (statement)
        {
            case BlockStatement b           : result = ExecuteBlock(b); break;
            case VarDeclaration v           : result = ExecuteVarDeclaration(v); break;
            case StatementExpression s      : result = ExecuteStatementExpr(s); break;
            case FunctionDeclaration f      : result = ExecuteFunctionDeclaration(f); break;
            case ArrayAssignmentStatement a : result = ExecuteArrayAssign(a); break;
            case AssignmentStatement a      : result = ExecuteVarAssign(a); break;
            case IfStatement i              : result = ExecuteIf(i); break;
            case WhileStatement w           : result = ExecuteWhile(w); break;
            case ThrowStatement t           : ExecuteThrow(t); result = ExecResult.None; break;
            case TryCatchStatement t        : result = ExecuteTryCatch(t); break;
            case ContinueStatement c        : result = ExecuteContinue(c); break;
            case BreakStatement br          : result = ExecuteBreak(br); break;
            case ReturnStatement r          : result = ExecuteReturn(r); break;
            case ArrayDeclaration a         : result = ExecuteArrayDeclaration(a); break;
            case ForStatement f             : result = ExecuteFor(f); break;
            default : throw new Exception("Unknown statement");
        };
        return result;
    }

    private ExecResult ExecuteTryCatch(TryCatchStatement t)
    {
        CheckFunc();

        var oldEnv = environment;
        environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, oldEnv);

        try
        {
            try 
            {
                var tryRes = ExecuteStatements(t.TryBlock.Statements);
                return tryRes;
            }
            catch (Exception ex)
            {
                environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, oldEnv);   
                if (t.MessageVarDeclaration != null)
                environment.Define(t.MessageVarDeclaration, new StringObject(ex.Message));

                var catchRes = ExecuteStatements(t.CatchBlock.Statements);
                return catchRes;
            }
        }
        finally
        {
            environment = oldEnv;
        }
    }


    private ExecResult ExecuteContinue(ContinueStatement c) => ExecResult.Continue();

    private void ExecuteThrow(ThrowStatement t)
    {
        CheckFunc();
        throw new DeepLangException(checkOn<StringObject>(Evaluate(t.Message)).Value);
    }

    private ExecResult ExecuteFor(ForStatement f)
    {
        CheckFunc();

        var oldEnv = environment;
        environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, oldEnv);

        try
        {
            if (f.StartStatement != null)
            {
                var initRes = Execute(f.StartStatement);
                if (initRes.Kind != FlowKind.None)
                    return initRes;
            }

            while (true)
            {
                if (f.Condition != null)
                {
                    var cond = checkOn<BoolObject>(Evaluate(f.Condition));
                    if (!cond.Value)
                        return ExecResult.None;
                }

                if (f.Block != null)
                {
                    var bodyRes = ExecuteStatements(f.Block.Statements);

                    if (bodyRes.Kind == FlowKind.Return) return bodyRes;

                    if (bodyRes.Kind == FlowKind.Break)
                        return ExecResult.None;
                }

                if (f.StepStatement != null)
                {
                    var stepRes = Execute(f.StepStatement);

                    if (stepRes.Kind == FlowKind.Return) return stepRes;

                    if (stepRes.Kind == FlowKind.Break)
                        return ExecResult.None;

                    if (stepRes.Kind == FlowKind.Continue)
                        continue;
                }
            }
        }
        finally
        {
            environment = oldEnv;
        }
    }




    private ExecResult ExecuteWhile(WhileStatement w)
    {
        CheckFunc();

        var oldEnv = environment;

        try
        {
            while (true)
            {
                if (!checkOn<BoolObject>(Evaluate(w.Condition)).Value)
                    return ExecResult.None;

                environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, oldEnv);

                var res = ExecuteStatements(w.Block.Statements);

                if (res.Kind == FlowKind.Return) return res;

                if (res.Kind == FlowKind.Break)
                    return ExecResult.None;

                if (res.Kind == FlowKind.Continue)
                    continue;
            }
        }
        finally
        {
            environment = oldEnv;
        }
    }


    private ExecResult ExecuteArrayAssign(ArrayAssignmentStatement a)
    {
        CheckFunc();
        var array = checkOn<ArrayObject>(environment.Get(a.Target.Name));
        var index = checkOn<NumberObject>(Evaluate(a.Index));
        var rigth = Evaluate(a.Rigth);

        switch (a.Operation)
        {
            case TokenType.Equate: array.Value[(int)index.Value].Equate(rigth); break;
            case TokenType.PlusEquate: array.Value[(int)index.Value].PlusEquate(rigth); break;
            case TokenType.MinusEquate: array.Value[(int)index.Value].MinusEquate(rigth); break;
            case TokenType.DivideEquate: array.Value[(int)index.Value].DivideEquate(rigth); break;
            case TokenType.MultiplyEquate: array.Value[(int)index.Value].MultiplyEquate(rigth); break;
            default: throw new Exception("Unknown operator " + a.Operation);
        }

        return ExecResult.None;
    }

    private ExecResult ExecuteArrayDeclaration(ArrayDeclaration a)
    {
        if (a.Var.Value is not ArrayExpression expr) throw new Exception($@"Cannot convert from ""{a.Var.Value}"" to ""{a.Var.Type}[]""");
        var value = Evaluate(expr);
        if (value is not ArrayObject array) throw new Exception($@"Cannot convert from ""{value}"" to ""{a.Var.Type}[]""");
        if (a.Length != -1 &&  array.Value.Length > a.Length) throw new Exception(@$"An array initializer of length ""{a.Length}"" is expected");
        
        environment.Define(a.Var.VarName, array);
        return ExecResult.None;
    }

    private ExecResult ExecuteStatements(Statement[] statements)
    {
        for (int i = 0; i < statements.Length; i++)
        {
            var res = Execute(statements[i]);
            if (res.Kind != FlowKind.None)
                return res;
        }

        return ExecResult.None;
    }

    private ExecResult ExecuteBlock(BlockStatement block)
    {
        CheckFunc();

        var prev = environment;
        environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, prev);
        var result = ExecuteStatements(block.Statements);
        environment = prev;
        return result;
    }

    private bool IsTrue(Expression expr) => checkOn<BoolObject>(Evaluate(expr)).Value;

    private ExecResult ExecuteScopedBlock(BlockStatement block, string blockType)
    {
        var oldEnv = environment;
        environment = new DLEnvironment(DLEnvironment.EnvironmentType.Local, environment);
        var result = ExecuteStatements(block.Statements);
        environment = oldEnv;
        return result;
    }




    private ExecResult ExecuteIf(IfStatement stmt)
    {
        CheckFunc();

        if (IsTrue(stmt.If.Condition))
            return ExecuteScopedBlock(stmt.If.Block, "if");

        foreach (var elif in stmt.ElseIfs)
        {
            if (IsTrue(elif.Condition))
                return ExecuteScopedBlock(elif.Block, "if");
        }

        if (stmt.ElseBlock != null)
            return ExecuteScopedBlock(stmt.ElseBlock.Block, "if");

        return ExecResult.None;
    }



    private ExecResult ExecuteBreak(BreakStatement br)
    {
        CheckFunc();

        return ExecResult.Break();
    }


    private ExecResult ExecuteReturn(ReturnStatement r)
    {
        CheckFunc();
        var value = Evaluate(r.Value);
        return ExecResult.Return(value);
    }

    private ExecResult ExecuteFunctionDeclaration(FunctionDeclaration f)
    {
        if (!CheckGlobal())
            throw new Exception("Cannot declarate function inside function");

        var func = new UserFunctionObject(f, global);
        global.Define(f.FuncName, func);

        if (func.Name == "main")
        {
            if (MainFunction != null)
                throw new Exception("More than 1 entry point to the program was found");

            if (func.ReturnType != TokenType.NumExpression &&
                func.ReturnType != TokenType.VoidExpression)
                throw new Exception("Entry point must return a number or void");
            if (func.Parameters.Length != 0 && !(func.Parameters.Length == 1 
                && func.Parameters[0].Type == TokenType.StringExpression && func.Parameters[0].isArray))
                throw new Exception("The entry point must not take any arguments or 1 argument of type \"string[]\" for args");

            MainFunction = func;
        }

        return ExecResult.None;
    }

    private ExecResult ExecuteVarDeclaration(VarDeclaration v)
    {
        var result = Evaluate(v.Value);
        DLObject value = result;
        if (value is VoidObject)
            throw new Exception("Cannot use functions that return void on variables");

        if (v.Type != TokenType.Auto && !value.Equals(v.Type))
        {
            if (!Lists.Types.TryGetValue(v.Type, out var type))
                throw new Exception(@$"Cannot convert from ""{value}"" to ""{v.Type}""");

            value = value.Convert(type);
        }

        environment.Define(v.VarName, value);
        return ExecResult.None;
    }

    private ExecResult ExecuteVarAssign(AssignmentStatement f)
    {
        CheckFunc();

        var obj = environment.Get(f.Target.Name);
        var value = Evaluate(f.Rigth);

        switch (f.Operation)
        {
            case TokenType.Equate: obj.Equate(value); break;
            case TokenType.PlusEquate: obj.PlusEquate(value); break;
            case TokenType.MinusEquate: obj.MinusEquate(value); break;
            case TokenType.DivideEquate: obj.DivideEquate(value); break;
            case TokenType.MultiplyEquate: obj.MultiplyEquate(value); break;
            default: throw new Exception("Unknown operator " + f.Operation);
        }

        return ExecResult.None;
    }

    private ExecResult ExecuteStatementExpr(StatementExpression f)
    {
        CheckFunc();

        switch (f.Expression)
        {
            case FunctionExpression func:
                var res = ExecuteFunction(func);
                break;

            case UnaryExpression una:
                var _res = Evaluate(una);
                break;

            default:
                throw new Exception("Unknown statement-expression");
        }

        return ExecResult.None;
    }

    private ExecResult ExecuteFunction(FunctionExpression f)
        => ExecuteFunctionInternal(f);

    private ExecResult ExecuteFunctionInternal(FunctionExpression f)
    {
        var args = EvaluateMany(f.Arguments);

        var callable = checkOn<FunctionObject>(environment.ResolveCallable(f.FuncName.Name, args));

        return callable.Invoke(this, args);
    }

    private DLObject Evaluate(Expression ex)
    {
        DLObject? result = null;
        switch (ex)
        {
            case NumberExpression i      : result = new NumberObject(i.Value); break;
            case StringExpression i      : result = new StringObject(i.Value); break;
            case BoolExpression i        : result = new BoolObject(i.Value); break;
            case BinaryExpression i      : result = EvalBinary(i); break;
            case KeyWordExpression i     : result = EvalKeyWord(i); break;
            case IdentiferExpression i   : result = environment.Get(i.Name); break;
            case NullExpression          : throw new Exception("To do: nullable");
            case VoidExpression          : result = new VoidObject(); break;
            case FunctionExpression f    : 
                result = ExecuteFunctionInternal(f).ReturnValue ?? new VoidObject();
                break;
            case UnaryExpression u       : result = EvalUnary(u); break;
            case ArrayExpression a       : result = EvalArray(a); break;
            case ArrayGetExpression a    : result = EvalArrayGet(a); break;
            default : throw new Exception("Unknown expression");
        }
        return result;

    }

    private DLObject EvalArrayGet(ArrayGetExpression a)
    {
        var array = checkOn<ArrayObject>(environment.Get(a.ArrayName.Name));
        if (array.ArrayType == null) throw new Exception("Array is empty");
        var index = checkOn<NumberObject>(Evaluate(a.Index));
        var intIndex = (int)index.Value;
        if (intIndex >= array.Value.Length) throw new Exception("Index was outside the bounds of the array");
        return array.Value[intIndex];
    }

    private ArrayObject EvalArray(ArrayExpression a)
    {
        if (a.IsEmpty) return new ArrayObject(Array.Empty<DLObject>(), null);
        var values = new List<DLObject>();
        var typeName = "";
        for (int i = 0; i < a.Expressions.Length; i++)
        {    
            var c = Evaluate(a.Expressions[i]);
            if (typeName == "") typeName = c.ToString();
            else if (c.ToString() != typeName) throw new ConvertException(c.ToString(), typeName);
            values.Add(c);
        }
        return new ArrayObject(values.ToArray(), new TypeObject(typeName + "[]", Lists.VarTypes[typeName]));
    }

    private DLObject[] EvaluateMany(Expression[] ex)
    {
        var objs = new DLObject[ex.Length];
        for (int i = 0; i < ex.Length; i++)
            objs[i] = Evaluate(ex[i]);
        return objs;
    }

    private DLObject EvalUnary(UnaryExpression u)
    {
        var value = Evaluate(u.Target);

        switch (u.Operation)
        {
            case "++":
                {
                    if (u.IsPostfix)
                    {
                        value.PlusEquate(new NumberObject(1));
                        return value;
                    }
                    else
                    {
                        var old = checkOn<NumberObject>(value).Value;
                        value.PlusEquate(new NumberObject(1));
                        return new NumberObject(old);
                    }
                }

            case "--":
                {
                    if (u.IsPostfix)
                    {
                        value.MinusEquate(new NumberObject(1));
                        return value;
                    }
                    else
                    {
                        var old = checkOn<NumberObject>(value).Value;
                        value.MinusEquate(new NumberObject(1));
                        return new NumberObject(old);
                    }
                }
            case "-":
                if (value is not NumberObject n1)
                    throw new Exception($@"Operator ""-"" cannot be applied to operand of type ""{value}""");
                return new NumberObject(-n1.Value);

            case "+":
                if (value is not NumberObject n2)
                    throw new Exception($@"Operator ""+"" cannot be applied to operand of type ""{value}""");
                return new NumberObject(n2.Value > 0 ? n2.Value : -n2.Value);

            case "!":
                if (value is not BoolObject b)
                    throw new Exception($@"Operator ""!"" cannot be applied to operand of type ""{value}""");
                return new BoolObject(!b.Value);

            default:
                throw new Exception("Invalid operator \"" + u.Operation + "\"");
        }
    }

    private DLObject EvalKeyWord(KeyWordExpression kw)
    {
        if (!Lists.VarTypes.TryGetValue(kw.Name, out var type))
            throw new Exception("Only variable types can be used for this expression");
        return new TypeObject(kw.Name, type);
    }

    private DLObject EvalBinary(BinaryExpression binary)
        => EvalOp(Evaluate(binary.Left), binary.Operation, Evaluate(binary.Right));

    private DLObject EvalOp(DLObject l, string op, DLObject r)
    {
        if (l is VoidObject) throw new Exception(@$"Use of unassigned local variable {l}");
        if (r is VoidObject) throw new Exception(@$"Use of unassigned local variable {r}");

        if (Lists.BinaryBoolOperandsStr.Contains(op))
        {
            return op switch
            {
                "==" => new BoolObject(l.Equals(r)),
                "!=" => new BoolObject(l.NotEquals(r)),
                ">" => new BoolObject(l.Greater(r)),
                ">=" => new BoolObject(l.GreaterOrEquals(r)),
                "<" => new BoolObject(l.Less(r)),
                "<=" => new BoolObject(l.LessOrEquals(r)),
                _ => throw new Exception("Unknown operator " + op)
            };
        }

        if (l is BoolObject lb && r is BoolObject rb)
        {
            return op switch
            {
                "&&" => new BoolObject(lb.Value && rb.Value),
                "||" => new BoolObject(lb.Value || rb.Value),
                _ => throw new Exception("Unknown operator " + op)
            };
        }

        if (l is NumberObject li && r is NumberObject ri)
        {
            return op switch
            {
                "+" => new NumberObject(li.Value + ri.Value),
                "-" => new NumberObject(li.Value - ri.Value),
                "*" => new NumberObject(li.Value * ri.Value),
                "/" => new NumberObject(li.Value / ri.Value),
                _ => throw new Exception("Unknown operator " + op)
            };
        }

        if (op == "<<")
        {
            if (l is not TypeObject lt)
                throw new Exception("For conversion expressions on the left side, only variable types can be used");
            return r.Convert(lt);
        }

        if (l is StringObject ls && r is StringObject rs)
        {
            return op switch
            {
                "+" => new StringObject(ls.Value + rs.Value),
                _ => throw new Exception("Unknown operator " + op)
            };
        }

        throw new Exception("Invalid operands");
    }

    private void CheckFunc()
    {
        if (environment.Type == DLEnvironment.EnvironmentType.Global ||
            environment.Type == DLEnvironment.EnvironmentType.Class)
            throw new Exception("Cannot do this outside of a function");
    }

    private bool CheckGlobal()
        => environment.Type == DLEnvironment.EnvironmentType.Class ||
           environment.Type == DLEnvironment.EnvironmentType.Global;
}
