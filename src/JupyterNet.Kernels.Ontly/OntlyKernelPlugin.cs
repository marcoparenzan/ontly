using JupyterNet.Kernels.Abstractions;

namespace JupyterNet.Kernels.Ontly;

/// <summary>The entire surface JupyterNet.Host needs to load this plugin — see IKernelPlugin.</summary>
public sealed class OntlyKernelPlugin : IKernelPlugin
{
    public string KernelId => "ontly";

    public IKernel CreateKernel(INotebookHost notebookHost) => new OntlyKernel();
}
