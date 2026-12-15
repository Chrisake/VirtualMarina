using System.Runtime.InteropServices;
using OpenTK.GLControl;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace VirtualMarina.WinForms;

/// <summary>
/// The OpenGL surface inside <see cref="MarinaViewControl"/>: a GLControl whose context is always deleted with its window.
/// </summary>
/// <remarks>
/// When a form closes, Windows tears it down from the top, and some drivers then refuse any further call on the context
/// ("The handle is invalid"). OpenTK turns GLFW's report of that into an exception thrown out of the middle of
/// glfwDestroyWindow, which leaks the window and its context, and later ends the process from NativeWindow's finalizer.
/// GLFW itself carries on after such an error, so its errors are left unreported while it destroys the window.
/// </remarks>
internal sealed class GlSurface(GLControlSettings settings, Action releaseResources) : GLControl(settings)
{
    /// <summary>Held for good: GLFW keeps only a pointer to it, which the garbage collector does not see.</summary>
    private static readonly GLFWCallbacks.ErrorCallback IgnoreErrors = (_, _) => { };

    protected override void OnHandleDestroyed(EventArgs e)
    {
        // Before errors go unreported: whoever frees GPU resources has to know whether the context could be made current.
        releaseResources();

        var previous = GLFW.SetErrorCallback(IgnoreErrors);
        try
        {
            base.OnHandleDestroyed(e);
        }
        finally
        {
            GLFW.SetErrorCallback(previous == IntPtr.Zero ? null! : Marshal.GetDelegateForFunctionPointer<GLFWCallbacks.ErrorCallback>(previous));
        }
    }
}
