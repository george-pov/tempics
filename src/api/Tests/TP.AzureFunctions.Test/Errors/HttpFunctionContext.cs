using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace TP.AzureFunctions.Test.Errors;

internal sealed class HttpFunctionContext : FunctionContext
{
    private readonly FunctionDefinition _definition;
    private readonly TestFeatures _features = new();

    public HttpFunctionContext(HttpContext? http, string functionName)
    {
        _definition = new TestDefinition(functionName);
        if (http is not null)
        {
            Items["HttpRequestContext"] = http;
            var featureType = typeof(FunctionContext).Assembly.GetType(
                "Microsoft.Azure.Functions.Worker.Context.Features.IFunctionBindingsFeature", true)!;
            var bindings = DispatchProxy.Create(featureType, typeof(BindingsProxy));
            _features.Set(featureType, bindings);
        }
    }

    public override string InvocationId => "test-invocation";
    public override string FunctionId => "test-function";
    public override TraceContext TraceContext => throw new NotSupportedException();
    public override BindingContext BindingContext => throw new NotSupportedException();
    public override RetryContext RetryContext => throw new NotSupportedException();
    public override IServiceProvider InstanceServices { get; set; } = null!;
    public override FunctionDefinition FunctionDefinition => _definition;
    public override IDictionary<object, object> Items { get; set; } = new Dictionary<object, object>();
    public override IInvocationFeatures Features => _features;

    private sealed class TestFeatures : IInvocationFeatures
    {
        private readonly Dictionary<Type, object> _features = [];

        public void Set<T>(T instance) => _features[typeof(T)] = instance!;

        public T? Get<T>() => _features.TryGetValue(typeof(T), out var feature)
            ? (T)feature : default;

        public void Set(Type type, object instance) => _features[type] = instance;

        public IEnumerator<KeyValuePair<Type, object>> GetEnumerator() => _features.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public class BindingsProxy : DispatchProxy
    {
        private object? _result;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name switch
            {
                "get_InvocationResult" => _result,
                "set_InvocationResult" => SetResult(args),
                _ => throw new NotSupportedException(targetMethod?.Name)
            };

        private object? SetResult(object?[]? args)
        {
            _result = args?[0];
            return null;
        }
    }

    private sealed class TestDefinition(string name) : FunctionDefinition
    {
        public override ImmutableArray<FunctionParameter> Parameters => [];
        public override string PathToAssembly => "test";
        public override string EntryPoint => "test";
        public override string Id => "test-id";
        public override string Name => name;
        public override IImmutableDictionary<string, BindingMetadata> InputBindings =>
            ImmutableDictionary<string, BindingMetadata>.Empty;
        public override IImmutableDictionary<string, BindingMetadata> OutputBindings =>
            ImmutableDictionary<string, BindingMetadata>.Empty;
    }
}
