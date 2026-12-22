using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
static class DialoguePatch {
    static Instruction Emit(ILProcessor il,OpCode o){var i=il.Create(o);il.Append(i);return i;}
    static void Check(bool ok,string m){if(!ok)throw new InvalidOperationException(m);}
    internal static void Apply(string input,string output){
        string dir=Path.GetDirectoryName(input);
        using(var mod=ModuleDefinition.ReadModule(input))
        using(var core=ModuleDefinition.ReadModule(Path.Combine(dir,"UnityEngine.CoreModule.dll")))
        using(var audio=ModuleDefinition.ReadModule(Path.Combine(dir,"UnityEngine.AudioModule.dll"))) {
            var t=mod.GetType("GlobalDialogue");
            var update=t.Methods.Single(x=>x.Name=="Update");
            var advance=t.Methods.Single(x=>x.Name=="NextDialogue");
            var start=t.Methods.Single(x=>x.Name=="ActionDialogue");
            var aCall=start.Body.Instructions.Single(x=>x.Offset==0xD0);
            var nCall=advance.Body.Instructions.Single(x=>x.Offset==0x137);
            var startCoroutine=(MethodReference)aCall.Operand;
            Check(startCoroutine.Name=="StartCoroutine" && startCoroutine.FullName==((MethodReference)nCall.Operand).FullName
                && startCoroutine.Parameters[0].ParameterType.FullName=="System.Collections.IEnumerator","Unexpected timers");
            var anchor=update.Body.Instructions.Single(x=>x.Offset==0x1C);
            Check(anchor.OpCode==OpCodes.Ldarg_0 && ((FieldReference)anchor.Next.Operand).Name=="Answuses","Unexpected Update");
            var coroutine=new FieldDefinition("FariwalkPendingLine",FieldAttributes.Private,startCoroutine.ReturnType);
            t.Fields.Add(coroutine);
            var track=new MethodDefinition("FariwalkScheduleLine",MethodAttributes.Private,startCoroutine.ReturnType);
            track.Parameters.Add(new ParameterDefinition(startCoroutine.Parameters[0].ParameterType));
            t.Methods.Add(track);
            var e=track.Body.GetILProcessor();
            Emit(e,OpCodes.Ldarg_0); Emit(e,OpCodes.Ldarg_0); Emit(e,OpCodes.Ldarg_1);
            e.Append(e.Create(OpCodes.Callvirt,startCoroutine));
            e.Append(e.Create(OpCodes.Stfld,coroutine)); Emit(e,OpCodes.Ldarg_0);
            e.Append(e.Create(OpCodes.Ldfld,coroutine));Emit(e,OpCodes.Ret);
            foreach(var x in new[]{aCall,nCall}){x.OpCode=OpCodes.Call;x.Operand=track;}
            var key=core.GetType("UnityEngine.Input").Methods.Single(x=>x.Name=="GetKeyDown" && x.Parameters.Count==1 && x.Parameters[0].ParameterType.FullName=="UnityEngine.KeyCode");
            var stop=core.GetType("UnityEngine.MonoBehaviour").Methods.Single(x=>x.Name=="StopCoroutine" && x.Parameters.Count==1 && x.Parameters[0].ParameterType.FullName=="UnityEngine.Coroutine");
            var time=core.GetType("UnityEngine.Time").Methods.Single(x=>x.Name=="get_timeScale");
            var keys=core.GetType("UnityEngine.KeyCode");
            int k1=Convert.ToInt32(keys.Fields.Single(x=>x.Name=="Return").Constant), k2=Convert.ToInt32(keys.Fields.Single(x=>x.Name=="KeypadEnter").Constant);
            var equal=mod.ImportReference(core.GetType("UnityEngine.Object").Methods.Single(x=>x.Name=="op_Equality"));
            var audioStop=mod.ImportReference(audio.GetType("UnityEngine.AudioSource").Methods.Single(x=>x.Name=="Stop"&&x.Parameters.Count==0));
            var m=new MethodDefinition("FariwalkSkipLineOnEnter",MethodAttributes.Private,mod.TypeSystem.Void);t.Methods.Add(m);
            e=m.Body.GetILProcessor();
            var ret=e.Create(OpCodes.Ret);
            var skip=e.Create(OpCodes.Ldarg_0);
            var next=e.Create(OpCodes.Ldarg_0);
            e.Append(e.Create(OpCodes.Ldsfld,t.Fields.Single(x=>x.Name=="Action")));e.Append(e.Create(OpCodes.Brfalse, ret));
            Emit(e,OpCodes.Ldarg_0);e.Append(e.Create(OpCodes.Ldfld,t.Fields.Single(x=>x.Name=="St")));e.Append(e.Create(OpCodes.Brfalse,ret));
            Emit(e,OpCodes.Ldarg_0);e.Append(e.Create(OpCodes.Ldfld,t.Fields.Single(x=>x.Name=="Answuses")));e.Append(e.Create(OpCodes.Brtrue,ret));
            e.Append(e.Create(OpCodes.Call,mod.ImportReference(time)));e.Append(e.Create(OpCodes.Ldc_R4,0f));e.Append(e.Create(OpCodes.Ble_Un,ret));
            e.Append(e.Create(OpCodes.Ldc_I4,k1));e.Append(e.Create(OpCodes.Call,mod.ImportReference(key)));e.Append(e.Create(OpCodes.Brtrue,skip));
            e.Append(e.Create(OpCodes.Ldc_I4,k2));e.Append(e.Create(OpCodes.Call,mod.ImportReference(key)));e.Append(e.Create(OpCodes.Brfalse,ret));
            e.Append(skip);e.Append(e.Create(OpCodes.Ldfld,coroutine));e.Append(e.Create(OpCodes.Brfalse,ret));
            Emit(e,OpCodes.Ldarg_0);Emit(e,OpCodes.Ldarg_0);e.Append(e.Create(OpCodes.Ldfld,coroutine));
            e.Append(e.Create(OpCodes.Callvirt,mod.ImportReference(stop)));
            Emit(e,OpCodes.Ldarg_0);Emit(e,OpCodes.Ldnull);e.Append(e.Create(OpCodes.Stfld,coroutine));
            var voice=t.Fields.Single(x=>x.Name=="AudioObject");
            e.Append(e.Create(OpCodes.Ldsfld,voice));Emit(e,OpCodes.Ldnull);e.Append(e.Create(OpCodes.Call,equal));
            e.Append(e.Create(OpCodes.Brtrue,next));
            e.Append(e.Create(OpCodes.Ldsfld,voice));e.Append(e.Create(OpCodes.Callvirt,audioStop));
            e.Append(next);e.Append(e.Create(OpCodes.Callvirt,advance));e.Append(ret);
            var u=update.Body.GetILProcessor();
            var call=u.Create(OpCodes.Call,m);u.InsertAfter(anchor,call);u.InsertAfter(call,u.Create(OpCodes.Ldarg_0));
            mod.Write(output);
        }
        using(var mod=ModuleDefinition.ReadModule(output)){
            var t=mod.GetType("GlobalDialogue");var skip=t.Methods.Single(x=>x.Name=="FariwalkSkipLineOnEnter");
            var names=skip.Body.Instructions.Select(x=>(x.Operand as MethodReference)==null?"":((MethodReference)x.Operand).Name).ToArray();
            Check(names.Count(x=>x=="GetKeyDown")==2 && names.Count(x=>x=="StopCoroutine")==1 && Array.IndexOf(names,"StopCoroutine")<Array.IndexOf(names,"NextDialogue") && names.Count(x=>x=="NextDialogue")==1 && !names.Contains("AnswerClick"),"Skip verification failed");
            Check(new[]{"ActionDialogue","NextDialogue"}.All(x=>t.Methods.Single(y=>y.Name==x).Body.Instructions.Any(i=>i.Operand is MethodReference&&((MethodReference)i.Operand).Name=="FariwalkScheduleLine")),"Timer verification failed");
        }
    }
}