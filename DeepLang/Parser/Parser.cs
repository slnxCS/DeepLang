using DeepLang.Lexer;
using DeepLang.Parser.AST;

namespace DeepLang.Parser;

public class Parser
{
    private readonly Token[] tokens;
    private int pos = 0;

    private void advance(int count = 1) => pos += count;
    private Token current => tokens[pos];
    private Token? next => pos == tokens.Length - 1? null : tokens[pos+1];
    private Token? last => pos == 0? null : tokens[pos-1];

    private bool match(TokenType type)
    {
        if (current.Type == type)
        {
            advance();
            return true;
        }
        return false;
    }

    private void throwException(string message)
    {
        throw new Exception(message);
    }

    private bool checkID(out NameExpression? id, out bool isArray,out Expression? arrayIndex)
    {
        if (!match(TokenType.Identifer)) 
        {
            id = null;
            arrayIndex = null;
            isArray = false;
            return false;
        }
        int len = 1;
        if (match(TokenType.Appeal))
        {
            len++;
            advance(-1);
        }
        while (match(TokenType.Appeal))
        {
            if (!match(TokenType.Identifer)) throw new Exception("Excepted identifier after ::" );
            len++;
        }
        advance(-len);
        id = parseQualifiedName();
        if (match(TokenType.OpenSquareBracket))
        {
            arrayIndex = parseExpression();
            consume(TokenType.CloseSquareBracket, "Expected ]");
            isArray = true;
        }
        else
        {
            isArray = false;
            arrayIndex = null;
        }
        return true;
    }

    private bool checkID(out NameExpression? id, TokenType[] expected, string errorMsg)
    {
        bool matched = false;
        for (int i = 0; i < expected.Length; i++) 
        {
            if (match(expected[i])) 
            {
                matched = true;
                break;
            }
            else if (match(TokenType.Identifer))
            {
                var name = last.Lexeme;
                if (!Lists.VarTypes.TryGetValue(name, out var type))
                {
                    matched = false;
                    advance(-1);
                }
                else 
                {
                    matched = true;
                    break;
                }
            }
        }
        if (!matched)
        {
            id = null;
            return false;
        }

        int len = 1;
        if (match(TokenType.Appeal))
        {
            len++;
            advance(-1);
        }
        while (match(TokenType.Appeal))
        {
            if (!match(TokenType.Identifer)) throw new Exception("Excepted identifier after ::" );
            len++;
        }
        advance(-len);
        id = parseQualifiedName(expected, errorMsg);
        return true;
    }

    private bool match(TokenType[] expected, out TokenType? matched)
    {
        foreach (var item in expected)
        {
            if (match(item))
            {
                matched = item;
                return true;
            }
            else if (match(TokenType.Identifer))
            {
                var name = last.Lexeme;
                if (!Lists.VarTypes.TryGetValue(name, out var type))
                {
                    advance(-1);
                    break;
                }
                matched = item;
                return true;
            }
        }
        matched = null;
        return false;
    }

    private Token consume(TokenType type, string errorMsg)
    {
        if (current.Type == type)
        {
            return tokens[pos++];
        }
        throw new Exception(errorMsg );
    }

    private Statement parseStatement()
    {
        // чем гуще лес if else if else (to do)
        if (match(TokenType.New))
            return parseVarDeclaration(false);
        if (match(TokenType.Auto))
            return parseVarDeclaration(true);
        else if (match(TokenType.FuncExpression))
            return parseFuncDecl();
        else if (match(TokenType.Return))
            return parseReturn();
        else if (match(Lists.UnarySuffixOperands.ToArray(), out var _)) 
                return new StatementExpression(parseUnaryStatement(false));
        else if (match(Lists.StopTypes.ToArray(), out var stop))
            return parseStop(stop.GetValueOrDefault());
        else if (match(TokenType.If))
            return parseIfStatement();
        else if (match(TokenType.While))
            return parseBlock(TokenType.While);
        else if (match(TokenType.For))
            return parseFor();
        else if (match(TokenType.LeftCurlyBrace))
            return parseBlock(TokenType.LeftCurlyBrace);
        else if (match(TokenType.Throw))
            return parseThrow();
        else if (match(TokenType.Try))
            return parseTryCatch();
        else if (match(TokenType.Semicolon))
            return parseStatement();
        else if (checkID(out var id, out var isArray, out var arIndex))
        {
            if (match(Lists.BinaryOperands.ToArray(), out var op))
                return parseAssign(id.Name, op.GetValueOrDefault(), isArray, arIndex);   
            if (match(TokenType.OpenParenthesis))
                return parseFunction(id);
            if (match(Lists.UnaryPostfixOperands.ToArray(), out var postfix))
            {
                if (isArray) 
                    return new StatementExpression(
                        parseArrayUnaryPostfixStatement(id, Lists.UnaryPostfixOperandsStr[postfix.GetValueOrDefault()], arIndex));
                return new StatementExpression(parseUnaryStatement(true));
            }
        }
        throw new Exception("Unkown statement: " + "\"" + current.Lexeme + "\"");
    }

    private TryCatchStatement parseTryCatch()
    {
        /*
            try ->
            {
            
            }
            catch : varName ->
            {

            }
        */

        consume(TokenType.Arrow, "Expected ->");
        consume(TokenType.LeftCurlyBrace, "Expected {");
        var tryBlock = new List<Statement>();
        while (!match(TokenType.RigthCurlyBrace)) tryBlock.Add(parseStatement());
        consume(TokenType.Catch, "Expected catch block");
        string? varName = null;
        if (match(TokenType.SetType)) varName = consume(TokenType.Identifer, "Expected variable name").Lexeme;
        consume(TokenType.Arrow, "Expected ->");
        consume(TokenType.LeftCurlyBrace, "Expected {");
        var catchBlock = new List<Statement>();
        while(!match(TokenType.RigthCurlyBrace)) catchBlock.Add(parseStatement());
        return new TryCatchStatement(new BlockStatement(catchBlock.ToArray()), new BlockStatement(tryBlock.ToArray()), varName);
    }

    private ThrowStatement parseThrow()
    {
        var expr = parseExpression();
        consume(TokenType.Semicolon, "Expected ;");
        return new ThrowStatement(expr);
    }

    private ForStatement parseFor()
    {
        // for (auto i = 0; i <= 10; i++;) ->
        // {
        //    ...
        // }

        consume(TokenType.OpenParenthesis, "Expected (");
        Statement? startStatement = null;
        if (!match(TokenType.Semicolon))
        {
            startStatement = parseStatement();
        }
        Expression? condition = null;
        if (!match(TokenType.Semicolon))
        {
            condition = parseExpression();
            consume(TokenType.Semicolon, "Expected ;");
        }
        Statement? stepStatement = null;
        if (!match(TokenType.Semicolon))
        {
            stepStatement = parseStatement();
        }
        consume(TokenType.CloseParenthesis, "Expected )");
        var block = new List<Statement>();
        if (match(TokenType.Arrow))
        {
            consume(TokenType.LeftCurlyBrace, "Expected {");
            while(!match(TokenType.RigthCurlyBrace)) block.Add(parseStatement());
        }
        else if (!match(TokenType.Semicolon)) block.Add(parseStatement());
        return new ForStatement(stepStatement, condition, startStatement,
            block.Count == 0? null : new BlockStatement(block.ToArray()));
    }

    private IfStatement parseIfStatement()
    {
        /*
            if (true == true) ->
            {
                ...
            }
            else if (false != true) ->
            {
                ...
            }
            else ->
            {
                ...
            }
        */

        consume(TokenType.OpenParenthesis, "Expected ( before condition");
        var condition = parseExpression();
        consume(TokenType.CloseParenthesis, "Expected ) after condition");
        var ifBlock = new List<Statement>();
        if (match(TokenType.Arrow))
        {
            consume(TokenType.LeftCurlyBrace, "Expected { after ->");
            while (!match(TokenType.RigthCurlyBrace)) ifBlock.Add(parseStatement());
        }
        else if (!match(TokenType.Semicolon))ifBlock.Add(parseStatement());
        var elifClauses = new List<IfClause>();
        while (match(TokenType.Else) && match(TokenType.If))
        {
            consume(TokenType.OpenParenthesis, "Expected ( before condition");
            var elifCondition = parseExpression();
            consume(TokenType.CloseParenthesis, "Expected ) after condition");
            var elifBlock = new List<Statement>();
            if (match(TokenType.Arrow))
            {
                consume(TokenType.LeftCurlyBrace, "Expected { after ->");
                while(!match(TokenType.RigthCurlyBrace)) elifBlock.Add(parseStatement());
                elifClauses.Add(new IfClause(elifCondition, new BlockStatement(elifBlock.ToArray())));
            }
            else if (!match(TokenType.Semicolon)) elifClauses.Add(new IfClause(elifCondition, new BlockStatement(new []{parseStatement()})));
        }

        var elseBlock = new List<Statement>();

        if (last?.Type == TokenType.Else)
        {
            if (match(TokenType.Arrow))
            {
                consume(TokenType.LeftCurlyBrace, "Expected { after ->");
                while (!match(TokenType.RigthCurlyBrace)) elseBlock.Add(parseStatement());
            }
            else if (!match(TokenType.Semicolon)) elseBlock.Add(parseStatement());
        }

        return new IfStatement
            (new IfClause(condition, new BlockStatement(ifBlock.ToArray())), elifClauses.ToArray(), new BlockStatement(elseBlock.ToArray()));
    }
    private StopStatement parseStop(TokenType type)
    {
        consume(TokenType.Semicolon, "Expected ;");
        return type switch
        {
            TokenType.Break => new BreakStatement(),
            TokenType.Continue => new ContinueStatement(),
            _ => throw new Exception("Invalid stop keyword" )
        };
    }

    private Statement parseBlock(TokenType type)
    {
        if (type == TokenType.LeftCurlyBrace)
        {
            var _block = new List<Statement>();
            _block = new List<Statement>();
            while(!match(TokenType.RigthCurlyBrace)) _block.Add(parseStatement());
            return new BlockStatement(_block.ToArray());
        }
        consume(TokenType.OpenParenthesis, "Expected (");
        var condition = parseExpression();
        consume(TokenType.CloseParenthesis, "Expected )");
        var block = new List<Statement>();
        if (match(TokenType.Arrow)) 
        {
            consume(TokenType.LeftCurlyBrace, "Expected {");
            block = new List<Statement>();
            while(!match(TokenType.RigthCurlyBrace)) block.Add(parseStatement());
        }
        else block.Add(parseStatement());
        return type switch
        {
            TokenType.While => new WhileStatement(new BlockStatement(block.ToArray()), condition),
            _ => throw new Exception("Unknown block" ),
        };
    }

    private Expression parseUnaryStatement(bool isPostfix)
    {
        advance(isPostfix? -2 : -1);
        var result = parseExpression();
        consume(TokenType.Semicolon, "Expected ;");
        return result;
    }

    private Expression parseArrayUnaryPostfixStatement(NameExpression target, string operation, Expression index)
    {
        consume(TokenType.Semicolon, "Expected ;");
        return new UnaryExpression(operation, new ArrayGetExpression(index, target), true);
    }

    private ReturnStatement parseReturn()
    {
        if (!match(TokenType.Semicolon)) 
        {
            var ret = new ReturnStatement(parseExpression());
            consume(TokenType.Semicolon, "Expected ;");
            return ret;
        }
        return new ReturnStatement(new VoidExpression());
    }

    private FunctionDeclaration parseFuncDecl()
    {
        // func Main(arg : string) : num ->
        // {
        //      ...
        // }
        //
        // func Main1() ->
        // {
        //      ...
        // }
        
        var name=consume(TokenType.Identifer, "Expected function name").Lexeme;
        if (Lists.KeyWords.ContainsKey(name)) 
            throw new Exception("Cannot use keywords to name functions" );
        consume(TokenType.OpenParenthesis, "Expected (");
        var parameters = new List<FunctionParameter>();
        while (!match(TokenType.CloseParenthesis))
        {
            parameters.Add(parseParameter(parameters.Count == 0));
        }
        var fnArgType = TokenType.NULL;
        if (match(TokenType.SetType)) 
        {
            if (!checkID(out var fnTypeStr, Lists.VarTypes.Values.ToArray(), "expected argument type")) 
                throw new Exception("expected argument type" );
            if (!Lists.VarTypes.TryGetValue(fnTypeStr.Name, out fnArgType)) 
                throw new Exception($"The type {fnTypeStr.Name} could not be found" );
        }
        else fnArgType = TokenType.VoidExpression;
        var statements = new List<Statement>();
        if (match(TokenType.Arrow)) 
        {
            if (match(TokenType.LeftCurlyBrace))
            {
                while (!match(TokenType.RigthCurlyBrace))
                {
                    statements.Add(parseStatement());
                }   
            }
            else statements.Add(parseStatement());
        }
        else if (!match(TokenType.Semicolon)) throw new Exception("Expected ; or ->" );
        return new FunctionDeclaration(new BlockStatement(statements.ToArray()), parameters.ToArray(), name, fnArgType);
    }

    private FunctionParameter parseParameter(bool isFirst)
    {
        if (!isFirst) consume(TokenType.Comma, "expected ,");
        var argName = consume(TokenType.Identifer, "expected argument name").Lexeme;
        consume(TokenType.SetType, "expected :");
        if (!checkID(out var argTypeStr, Lists.VarTypes.Values.ToArray(), "Unknown argument type")) 
            throw new Exception("Unknown argument type");
        if (!Lists.VarTypes.TryGetValue(argTypeStr.Name, out var argType)) 
            throw new Exception($"The type {argTypeStr.Name} could not be found" );
        bool isArray = false;
        if (match(TokenType.OpenSquareBracket))
        {
            consume(TokenType.CloseSquareBracket, "Expected ]");
            isArray = true;
        }
        return new(isArray, argType, argName);
    }

    private NameExpression parseQualifiedName()
    {
        var parts = new List<string>();

        parts.Add(consume(TokenType.Identifer, "Expected identifier").Lexeme);

        while (match(TokenType.Appeal))
        {
            parts.Add(consume(TokenType.Identifer, "Expected identifier after ::").Lexeme);
        }
        if (parts.Count > 1)
            return new QualifiedNameExpression(parts);
        else return new IdentiferExpression(parts[0]);
    }

    private NameExpression parseQualifiedName(TokenType[] expected, string errorMsg)
    {
        var parts = new List<string>();
        bool matched = false;
        for (int i = 0; i < expected.Length; i++)
        {
            if (match(expected[i]))
            {
                matched = true;
                parts.Add(last.Lexeme);
                break;
            }
            else if (match(TokenType.Identifer))
            {
                var name = last.Lexeme;
                if (!Lists.VarTypes.TryGetValue(name, out var type)) matched = false;
                else
                {
                    matched = true;
                    parts.Add(name);
                    break;
                }
            }
        }
        if (!matched) throw new Exception(errorMsg );

        while (match(TokenType.Appeal))
        {
            parts.Add(consume(TokenType.Identifer, "Expected identifier after ::").Lexeme);
        }
        if (parts.Count > 1)
            return new QualifiedNameExpression(parts);
        else return new IdentiferExpression(parts[0]);
    }

    private StatementExpression parseFunction(NameExpression id)
    {
        var args = new List<Expression>();
        if (!match(TokenType.CloseParenthesis))
        {
            do
            {
                args.Add(parseExpression());
            }while(match(TokenType.Comma));
            advance();
        }
        consume(TokenType.Semicolon, "Expected ;");
        return new StatementExpression(new FunctionExpression(id, args.ToArray()));
    }

    private AssignmentStatement parseAssign(string target, TokenType op, bool isArray, Expression? index)
    {
        var rigth = parseExpression();
        consume(TokenType.Semicolon, "Expected ;");
        if (isArray) return new ArrayAssignmentStatement(op, rigth, new IdentiferExpression(target), index);
        return new AssignmentStatement(op, rigth, new IdentiferExpression(target));
    }


    private Statement parseVarDeclaration(bool isAuto)
    {
        var name = consume(TokenType.Identifer, "Expected variable name").Lexeme;
        if (Lists.KeyWords.ContainsKey(name)) 
            throw new Exception("Cannot use keywords to name variables" );
        
        consume(TokenType.Equate, "Expected =");

        Expression value = parseExpression();
        TokenType? varType = TokenType.Auto;
        if (!isAuto) 
        {
            consume(TokenType.LeftAngleBrackets, "Expected >>");
            if (!match(Lists.VarTypes.Values.ToArray(), out varType)) 
                throw new Exception("Expected variable type" );
        }
        else if (match(TokenType.SetType)) 
            throw new Exception("For the auto, you don't need to specify the type." );

        if (match(TokenType.OpenSquareBracket))
        {
            if (match(TokenType.CloseSquareBracket))
            {
                consume(TokenType.Semicolon, "Expected ;");
                return new ArrayDeclaration(-1, new VarDeclaration(name, value, varType.GetValueOrDefault()));
            }
            var len = int.Parse(consume(TokenType.Number, "Expected [ or array length").Lexeme);
            consume(TokenType.CloseSquareBracket, "Expected ]");
            consume(TokenType.Semicolon, "Expected ;");
            return new ArrayDeclaration(len, new VarDeclaration(name, value, varType.GetValueOrDefault()));
        }

        consume(TokenType.Semicolon, "Expected ;");

        return new VarDeclaration(name, value, varType.GetValueOrDefault());
    }

    private Expression parseExpression()
    {
        return parseAndOr();
    }

    private Expression parseAndOr()
    {
        var expr = parseCondition();

        while (match(TokenType.And) || match(TokenType.Or))
        {
            var op = last.Lexeme;
            var right = parseCondition();
            expr = new BinaryExpression(op, right, expr);
        }

        return expr;
    }

    private Expression parseCondition()
    {
        var expr = parseAdditive();
        while (match(Lists.BinaryBoolOperandsTt.ToArray(), out var _))
        {
            var op = last.Lexeme;
            var right = parseAdditive();
            expr = new BinaryExpression(op, right, expr);
        }

        return expr;
    }

    private Expression parseAdditive()
    {
        var expr = parseMultiplicative();
        while (match(TokenType.Plus) || match(TokenType.Minus))
        {
            var op = last.Lexeme;
            var right = parseMultiplicative();
            expr = new BinaryExpression(op, right, expr);
        }
        return expr;
    }

    private Expression parseMultiplicative()
    {
        var expr = parseUnary();

        while (match(TokenType.Asterisk) || match(TokenType.Slash))
        {
            var op = last.Lexeme;
            var right = parseUnary();
            expr = new BinaryExpression(op, right, expr);
        }
        return expr;
    }

    private Expression parseUnary()
    {
        if (match(Lists.UnarySuffixOperands.ToArray(), out var unarys))
        {
            string op = last.Lexeme;
            Expression operand = parseUnary();
            return new UnaryExpression(op, operand, isPostfix: false);
        }

        Expression expr = parseConvertation();

        if (match(Lists.UnaryPostfixOperands.ToArray(), out var unaryp))
        {
            string op = last.Lexeme;
            return new UnaryExpression(op, expr, isPostfix: true);
        }

        return expr;
    }

    private Expression parseConvertation()
    {
        var expr = parsePrimary();
        while (match(TokenType.RigthAngleBrackets))
        {
            var right = parsePrimary();
            expr = new BinaryExpression("<<", right, expr);
        }
        return expr;
    }


    private Expression parsePrimary()
    {
        if (match(TokenType.Number))
        {
            return new NumberExpression(double.Parse(last.Lexeme.Replace('.',',')));
        }
        else if (match(TokenType.String))
        {
            return new StringExpression(last.Lexeme);
        }
        else if (match(TokenType.FalseKw) || match(TokenType.TrueKw))
        {
            return new BoolExpression(last?.Lexeme == "true");
        }
        else if (match(TokenType.OpenParenthesis))
        {
            var expr = parseExpression();
            consume(TokenType.CloseParenthesis, "Expected )");
            return expr;
        }
        else if (match(TokenType.LeftCurlyBrace))
        {
            if (match(TokenType.RigthCurlyBrace)) return new ArrayExpression(Array.Empty<Expression>(), true);
            List<Expression> values = new();
            do
            {
                values.Add(parseExpression());
            }
            while(match(TokenType.Comma));
            consume(TokenType.RigthCurlyBrace, "Expected }");
            return new ArrayExpression(values.ToArray(), false);
        }
        else if (checkID(out var id, out var isArray, out var arrayIndex))
        {
            if (isArray) return new ArrayGetExpression(arrayIndex, id);
            if (match(TokenType.OpenParenthesis)) 
            {
                List<Expression> args = new List<Expression>();
                if (!match(TokenType.CloseParenthesis)) 
                {
                    do
                    {
                        args.Add(parseExpression());
                    } while (match(TokenType.Comma));
                    advance();
                }
                return new FunctionExpression(id, args.ToArray());
            }
            else return new IdentiferExpression(last.Lexeme);
        }
        else if (match(Lists.KeyWords.Values.ToArray(), out var kw))
        {
            return new KeyWordExpression(last.Lexeme);
        }
        throw new Exception("Expected expression" );
    }

    public Parser(Token[] tokens)
    {
        this.tokens = tokens;
    }

    public Statement[] Parse()
    {
        var statements = new List<Statement>();
        while (current.Type != TokenType.EOF)
        {
            statements.Add(parseStatement());
        }
        statements.RemoveAll(x => x is VoidStatement);
        return statements.ToArray();
    }
}