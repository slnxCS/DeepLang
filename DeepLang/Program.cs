using DeepLang.Interpreter;
using DeepLang.Lexer;
using DeepLang.Parser;
using DeepLang.Parser.AST;
public class Program
{
    public static readonly string FileName = "code.dp";
    public static void Main(string[] args)
    {   
        if (args.Length == 0)
        {
            if (string.IsNullOrEmpty(FileName))
            {
                Console.WriteLine("Please, specify the file");
                return;
            }
            args = new [] {FileName};
        }
        if (args.Length >= 1 && !File.Exists(args[0]))
        {
            Console.WriteLine("Specified file does not exsist");
            return;
        }
        if (!args[0].EndsWith(".dp"))
        {
            Console.WriteLine("The file must have the extension .dp");
            return;
        }
        string file = File.ReadAllText(args[0]);
        var lexer = new Lexer(file);
        var tokens = lexer.Tokenize();

        var parser = new Parser(tokens);
        Statement[] statements;
        //try 
        //{
            statements = parser.Parse();
        //}
        //catch (Exception ex)
        //{
        //    Console.WriteLine("Parser exception: " + ex.Message);
        //    return;
        //}

        var interpreter = new Interpreter();
        //try 
        //{
            interpreter.Interpret(statements, args.Skip(1).ToArray().Length == 0? null : args.Skip(1).ToArray());
        //}
        //catch (Exception ex)
        //{
            //Console.WriteLine(ex.Message);
            //return;
        //}
        // code -> lexer -> tokens -> parser -> statements -> interpreter -> program
    }
}