namespace DeepLang.Objects.Environments;

public sealed class DLEnvironment
{
    private readonly Dictionary<string, DLObject> variables = new();
    private readonly Dictionary<string, List<FunctionObject>> functions = new();

    private readonly DLEnvironment? parent;

    public enum EnvironmentType
    {
        Global, Class, Function, Local
    }

    public EnvironmentType Type;

    public DLEnvironment(EnvironmentType type, DLEnvironment? parent = null)
    {
        this.parent = parent;
        Type = type;
    }

    public void Define(string name, DLObject obj)
    {
        if (obj is FunctionObject fo)
        {
            DefineFunction(fo);
            return;
        }

        if (variables.ContainsKey(name))
            throw new Exception($@"A local variable named ""{name}"" is already defined in this scope");

        variables.Add(name, obj);
    }

    public void Assign(string name, DLObject obj)
    {
        if (variables.ContainsKey(name))
        {
            variables[name] = obj;
            return;
        }

        if (parent != null)
        {
            parent.Assign(name, obj);
            return;
        }

        throw new Exception($"Undefined variable '{name}'");
    }

    public DLObject Get(string name)
    {
        if (variables.TryGetValue(name, out var value))
            return value;

        if (parent != null)
            return parent.Get(name);

        throw new Exception($"Undefined variable '{name}'");
    }

    public bool Contains(string name)
        => variables.ContainsKey(name) || (parent != null && parent.Contains(name));

    public void ClearDefs()
    {
        variables.Clear();
    }

    public void DefineFunction(FunctionObject fo)
    {
        var name = fo.Name;

        if (!functions.TryGetValue(name, out var list))
        {
            list = new List<FunctionObject>();
            functions.Add(name, list);
        }

        if (list.Any(existing => SameSignature(existing, fo)))
        {
            throw new Exception(
                $@"A function named ""{name}"" with the same signature is already defined in this scope");
        }

        list.Add(fo);
    }

    public bool HaveOverloads(string name)
    {
        if (functions.TryGetValue(name, out var list))
            return list.Count > 1;

        return parent != null && parent.HaveOverloads(name);
    }

    public bool ContainsFunctionName(string name)
    {
        if (functions.ContainsKey(name)) return true;
        return parent != null && parent.ContainsFunctionName(name);
    }

    public FunctionObject ResolveFunction(string name, DLObject[] args)
    {
        if (functions.TryGetValue(name, out var list))
        {
            foreach (var fn in list)
                if (SignatureMatchesArgs(fn, args))
                    return fn;
        }

        if (parent != null)
            return parent.ResolveFunction(name, args);

        throw new Exception($@"No overload for function ""{name}"" matches given arguments");
    }
    public DLObject ResolveCallable(string name, DLObject[] args)
    {
        if (functions.TryGetValue(name, out var list))
        {
            foreach (var fn in list)
                if (SignatureMatchesArgs(fn, args))
                    return fn;
        }
        else if (parent == null) throw new Exception($@"The name ""{name}"" does not exist in current context");

        if (parent != null)
            return parent.ResolveCallable(name, args);

        throw new Exception($@"No overload for function ""{name}"" matches given arguments");
    }

    private static bool SameSignature(FunctionObject a, FunctionObject b)
    {
        var pa = a.Parameters;
        var pb = b.Parameters;

        if (pa.Length != pb.Length) return false;

        for (int i = 0; i < pa.Length; i++)
        {
            if (pa[i].Type != pb[i].Type) return false;
            if (pa[i].isArray != pb[i].isArray) return false;
        }

        return true;
    }

    private static bool SignatureMatchesArgs(FunctionObject fn, DLObject[] args)
    {
        var pars = fn.Parameters;
        if (pars.Length != args.Length) return false;

        for (int i = 0; i < pars.Length; i++)
        {
            if (pars[i].isArray && args[i].IsArray && fn.Parameters[i].Type == Lexer.TokenType.NULL)
                return true;

            if (!args[i].Equals(pars[i].Type))
                return false;

            if (pars[i].isArray && !args[i].IsArray)
                return false;

            if (!pars[i].isArray && args[i].IsArray)
                return false;
        }

        return true;
    }
}
