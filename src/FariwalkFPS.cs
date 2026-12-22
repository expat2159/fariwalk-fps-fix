using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Program {
    const string Game="Fariwalk - The Prelude", Camera="Assembly-CSharp-firstpass.dll", Sword="Assembly-UnityScript.dll", Helper="FariwalkCamera.dll";
    const string CamOrig="1B7B08676445DCF050F6FF217F434BA1E412A3464A0846CA028560958660AAA8";
    const string SwordOrig="19F30A3400D1513337BD0B967231680B819927FE9A5D76505C76BD7B3720E245";
    const string Suffix=".fariwalkfps-original", Receipt="FariwalkFPS-installed.txt";
    static string Hash(string p){using(var a=SHA256.Create()) using(var f=File.OpenRead(p)) return BitConverter.ToString(a.ComputeHash(f)).Replace("-","");}
    static void Need(bool b,string m){if(!b)throw new InvalidOperationException(m);}
    static string FindGame(){
        var steam=(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string) ??
           Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
        var libraries=new List<string>{steam};
        var vdf=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
        if(File.Exists(vdf)) foreach(Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase)) libraries.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        foreach(var l in libraries){ var p=Path.Combine(l,@"steamapps\common",Game); if(File.Exists(Path.Combine(p,Game+".exe"))) return p; }
        throw new InvalidOperationException("Game not found. Supply the Steam game folder as the second argument.");
    }
    static void Inactive(string operation,string gamePath){
        if(operation=="check")return;
        foreach(var p in Process.GetProcessesByName(Game)) using(p) {
            string runningPath;
            try { runningPath=p.MainModule.FileName; }
            catch(InvalidOperationException) { if(p.HasExited)continue;throw; }
            Need(!String.Equals(runningPath,Path.Combine(gamePath,Game+".exe"),StringComparison.OrdinalIgnoreCase),"Close Fariwalk before changing its files.");
        }
    }
    static int Main(string[] args){
        try {
            string op=args.Length>0?args[0].ToLowerInvariant():"check";
            Need(op=="check"||op=="install"||op=="rollback","Usage: FariwalkFPS.exe check|install|rollback [game folder]");
            Need(args.Length<=2,"Too many arguments.");
            string g=Path.GetFullPath(args.Length==2?args[1]:FindGame());
            Need(File.Exists(Path.Combine(g,Game+".exe")),"Not a Fariwalk installation: "+g);
            string d=Path.Combine(g,Game+"_Data","Managed");
            string c=Path.Combine(d,Camera), s=Path.Combine(d,Sword), h=Path.Combine(d,Helper), receipt=Path.Combine(d,Receipt);
            Console.WriteLine(g);
            Need(File.Exists(c)&&File.Exists(s),"Game files not found.");
            if(File.Exists(receipt)){
                var hashes=File.ReadAllLines(receipt);
                Need(hashes.Length==3 && File.Exists(h) && Hash(c)==hashes[0] && Hash(s)==hashes[1] && Hash(h)==hashes[2],"Installed files changed. No changes were made. See Recovery in README.");
                Need(File.Exists(c+Suffix) && File.Exists(s+Suffix) && Hash(c+Suffix)==CamOrig && Hash(s+Suffix)==SwordOrig,"Original backups missing or changed. See Recovery in README.");
                if(op!="rollback"){Console.WriteLine("Both fixes already installed.");return 0;}
                Inactive(op,g);
                string temp=Path.Combine(d,"FariwalkFPS-rollback-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                bool cDone=false,sDone=false;
                try{
                    File.Copy(c+Suffix,Path.Combine(temp,Camera)); File.Copy(s+Suffix,Path.Combine(temp,Sword));
                    File.Replace(Path.Combine(temp,Camera),c,Path.Combine(temp,"modified-camera")); cDone=true;
                    File.Replace(Path.Combine(temp,Sword),s,Path.Combine(temp,"modified-sword")); sDone=true;
                    Need(Hash(c)==CamOrig && Hash(s)==SwordOrig,"Rollback verification failed.");
                    // Keep the remaining files recoverable until both replacements are verified.
                    File.Move(h,Path.Combine(temp,Helper));
                    File.Move(receipt,Path.Combine(temp,Receipt));
                } catch {
                    if(File.Exists(Path.Combine(temp,Helper))&&!File.Exists(h))File.Move(Path.Combine(temp,Helper),h);
                    if(sDone)File.Replace(Path.Combine(temp,"modified-sword"),s,null);
                    if(cDone)File.Replace(Path.Combine(temp,"modified-camera"),c,null);
                    throw;
                }
                Directory.Delete(temp,true);
                File.Delete(c+Suffix); File.Delete(s+Suffix);
                Console.WriteLine("Both original game files restored."); return 0;
            }
            Need(!File.Exists(c+Suffix)&&!File.Exists(s+Suffix)&&!File.Exists(h),"Other patch or partial install found. No changes were made. See Recovery in README.");
            Need(Hash(c)==CamOrig && Hash(s)==SwordOrig,"Unsupported or modified game build. No changes were made.");
            if(op=="check"){Console.WriteLine("Compatible: unmodified Windows Steam build of v1.6.");return 0;}
            Need(op=="install","Neither fix is installed by this patcher.");
            Inactive(op,g);
            string sourceHelper=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Helper);
            Need(File.Exists(sourceHelper),"Missing bundled camera helper. Extract the complete archive.");
            string scratch=Path.Combine(d,"FariwalkFPS-stage-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            bool cx=false,sx=false,hx=false;
            try {
                string pc=Path.Combine(scratch,Camera), ps=Path.Combine(scratch,Sword), ph=Path.Combine(scratch,Helper), pr=Path.Combine(scratch,Receipt);
                PatchCam(c,sourceHelper,pc); PatchSword(s,ps); File.Copy(sourceHelper,ph);
                var hashes=new[]{Hash(pc),Hash(ps),Hash(ph)};File.WriteAllLines(pr,hashes);
                Inactive(op,g);Need(Hash(c)==CamOrig && Hash(s)==SwordOrig,"Game files changed during preparation.");
                File.Move(ph,h);hx=true;
                File.Replace(pc,c,c+Suffix);cx=true;File.Replace(ps,s,s+Suffix);sx=true;
                Need(Hash(c)==hashes[0]&&Hash(s)==hashes[1]&&Hash(h)==hashes[2]&& Hash(c+Suffix)==CamOrig&&Hash(s+Suffix)==SwordOrig,"Installation verification failed.");
                File.Move(pr,receipt);
            } catch {
                if(sx)File.Replace(s+Suffix,s,null);
                if(cx)File.Replace(c+Suffix,c,null);
                if(hx)File.Delete(h);
                throw;
            } finally {try {Directory.Delete(scratch,true);}catch(IOException){}}
            Console.WriteLine("Installed both fixes. Start the game in Steam."); return 0;
        } catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
    static void PatchCam(string input,string helper,string output){
        using(var mod=ModuleDefinition.ReadModule(input))using(var aux=ModuleDefinition.ReadModule(helper)){
            var t=mod.GetType("UnityStandardAssets.Characters.FirstPerson.FirstPersonController");
            var m=t.Methods.Single(x=>x.Name=="FixedUpdate");
            var i=m.Body.Instructions.Single(x=>x.OpCode==OpCodes.Callvirt && ((MethodReference)x.Operand).Name=="Move" && ((MethodReference)x.Operand).DeclaringType.FullName=="UnityEngine.CharacterController");
            Need(i.Offset==0x203 && i.Next.OpCode==OpCodes.Stfld && ((FieldReference)i.Next.Operand).Name=="m_CollisionFlags","Unexpected controller layout.");
            Need(!m.Body.Instructions.Any(x=>x.Operand==i || (x.Operand is Instruction[] && ((Instruction[])x.Operand).Contains(i))),"Unexpected movement branch.");
            var ip=m.Body.GetILProcessor();ip.InsertBefore(i,ip.Create(OpCodes.Ldarg_0));ip.InsertBefore(i,ip.Create(OpCodes.Ldfld,t.Fields.Single(x=>x.Name=="m_Camera")));
            i.OpCode=OpCodes.Call;i.Operand=mod.ImportReference(aux.GetType("FariwalkCamera").Methods.Single(x=>x.Name=="Move"));
            mod.Write(output);
        }
        using(var mod=ModuleDefinition.ReadModule(output)){
            var t=mod.GetType("UnityStandardAssets.Characters.FirstPerson.FirstPersonController");
            var i=t.Methods.Single(x=>x.Name=="FixedUpdate").Body.Instructions.Single(x=>x.OpCode==OpCodes.Call && ((MethodReference)x.Operand).DeclaringType.FullName=="FariwalkCamera");
            Need(((MethodReference)i.Operand).Name=="Move" && ((FieldReference)i.Next.Operand).Name=="m_CollisionFlags","Camera patch validation failed.");
        }
    }
    static void PatchSword(string input,string output){
        using(var mod=ModuleDefinition.ReadModule(input)){
            var t=mod.GetType("ThePastTreeHoleCollider");var m=t.Methods.Single(x=>x.Name=="Update");
            var span=m.Body.Instructions.Where(x=>x.Offset<0x37).ToArray();
            Need(span.Length==15 && ((FieldReference)span[14].Operand).Name=="swrlp" && !t.Methods.Any(x=>x.Name=="FixedUpdate"),"Unexpected katana layout.");
            Need(!m.Body.Instructions.Skip(span.Length).Any(x=>(x.Operand is Instruction && span.Contains((Instruction)x.Operand)) || (x.Operand is Instruction[] && ((Instruction[])x.Operand).Any(span.Contains))),"Unexpected katana branch.");
            var n=new MethodDefinition("FixedUpdate",Mono.Cecil.MethodAttributes.Private,mod.TypeSystem.Void); t.Methods.Add(n);
            var old=m.Body.GetILProcessor();var dst=n.Body.GetILProcessor();
            foreach(var x in span){old.Remove(x);dst.Append(x);}dst.Append(dst.Create(OpCodes.Ret));
            mod.Write(output);
        }
        using(var mod=ModuleDefinition.ReadModule(output)){
            var t=mod.GetType("ThePastTreeHoleCollider");
            Need(t.Methods.Single(x=>x.Name=="FixedUpdate").Body.Instructions.Count==16 && t.Methods.Single(x=>x.Name=="OnTriggerEnter").Body.Instructions.Any(x=>x.Operand is MethodReference && ((MethodReference)x.Operand).Name=="Shot"),"Katana patch validation failed.");
        }
    }
}