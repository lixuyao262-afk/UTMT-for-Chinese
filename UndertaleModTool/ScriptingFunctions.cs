using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using UndertaleModLib;
using UndertaleModLib.Scripting;
using System.Security.Cryptography;
using UndertaleModLib.Models;
using UndertaleModLib.Decompiler;
using Microsoft.CodeAnalysis.Scripting.Hosting;
using System.Reflection;
using Newtonsoft.Json;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using System.IO.Pipes;
using System.Threading.Tasks;

namespace UndertaleModTool
{
    // 在此添加杂项脚本功能
    public partial class MainWindow : Window, INotifyPropertyChanged, IScriptInterface
    {
        public bool RunUMTScript(string path)
        {
            // 由 Grossley 提供
            if (!File.Exists(path))
            {
                ScriptError(path + " 不存在！");
                return false;
            }
            RunScript(path).GetAwaiter().GetResult();
            if (!ScriptExecutionSuccess)
                ScriptError("发生了 \"" + ScriptErrorType + "\" 类型的错误。错误信息如下：\n\n" + ScriptErrorMessage, ScriptErrorType);
            return ScriptExecutionSuccess;
        }
        public void InitializeScriptDialog()
        {
            if (scriptDialog == null)
            {
                scriptDialog = new LoaderDialog("脚本执行中...", "请稍候...");
                scriptDialog.Owner = this;
                scriptDialog.PreventClose = true;
            }
        }
        public bool LintUMTScript(string path)
        {
            // 由 Grossley 提供
            if (!File.Exists(path))
            {
                ScriptError(path + " 不存在！");
                return false;
            }
            try
            {
                CancellationTokenSource source = new CancellationTokenSource(100);
                CancellationToken token = source.Token;
                object test = CSharpScript.EvaluateAsync(File.ReadAllText(path), scriptOptions, this, typeof(IScriptInterface), token);
            }
            catch (CompilationErrorException exc)
            {
                ScriptError(exc.Message, "脚本编译错误");
                ScriptExecutionSuccess = false;
                ScriptErrorMessage = exc.Message;
                ScriptErrorType = "CompilationErrorException";
                return false;
            }
            catch (Exception)
            {
                // 使用 100 毫秒计时器可能在成功运行前超时，编译错误足够快可以通过。
                ScriptExecutionSuccess = true;
                ScriptErrorMessage = "";
                ScriptErrorType = "";
                return true;
            }
            return true;
        }
    }
}
