using JupyterSharp.Kernels.Abstractions;

namespace JupyterSharp.Kernels.Ontly;

/// <summary>The entire surface JupyterSharp.Host needs to load this plugin — see IKernelPlugin.</summary>
public sealed class OntlyKernelPlugin : IKernelPlugin
{
    public string KernelId => "ontly";

    public IKernel CreateKernel(INotebookHost notebookHost) => new OntlyKernel();
}
