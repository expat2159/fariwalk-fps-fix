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
    const string InstallerVersion="0.3.0", ReceiptPrefix="FariwalkFPS:";
    const string Dialogue="Assembly-UnityScript-firstpass.dll";
    const string DialogueOrig="94C2D0D0C3BBB0F386520FD71208BE40B3471E84C37F28A627BBB42574E8905D";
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
            string h=Path.Combine(d,Helper), receipt=Path.Combine(d,Receipt);
            var names=new[]{Camera,Sword,Dialogue};
            var originals=new[]{CamOrig,SwordOrig,DialogueOrig};
            var files=names.Select(n=>Path.Combine(d,n)).ToArray();
            Console.WriteLine(g);
            Need(files.All(File.Exists),"Game files not found.");
            int count=0;
            string[] installedHashes=null, priorReceipt=null;
            string priorVersion=null;
            if(File.Exists(receipt)){
                priorReceipt=File.ReadAllLines(receipt);
                if(priorReceipt.Length==3){priorVersion="0.1.0";count=2;installedHashes=priorReceipt;}
                else if(priorReceipt.Length==4){priorVersion="0.2.0";count=3;installedHashes=priorReceipt;}
                else if(priorReceipt.Length==5 && priorReceipt[0]==ReceiptPrefix+InstallerVersion){
                    priorVersion=InstallerVersion;count=3;installedHashes=priorReceipt.Skip(1).ToArray();
                } else throw new InvalidOperationException("Unknown patch version or damaged receipt. No changes were made.");
                Need(File.Exists(h) && Hash(h)==installedHashes[count] &&
                    Enumerable.Range(0,count).All(i=>Hash(files[i])==installedHashes[i]),
                    "Installed files changed. No changes were made. See Recovery in README.");
                Need(Enumerable.Range(0,count).All(i=>File.Exists(files[i]+Suffix) && Hash(files[i]+Suffix)==originals[i]),
                    "Original backups missing or changed. See Recovery in README.");
                Need(Enumerable.Range(count,files.Length-count).All(i=>!File.Exists(files[i]+Suffix) && Hash(files[i])==originals[i]),
                    "An additional game file has been modified. No changes were made.");
                if(op=="check" || (op=="install" && priorVersion==InstallerVersion)){
                    Console.WriteLine("FariwalkFPS v"+priorVersion+" is installed."+(priorVersion==InstallerVersion?"":" It can be upgraded with Install.cmd."));
                    return 0;
                }
            }
            if(op=="rollback"){
                Need(count>0,"No fixes are installed by this patcher.");
                Inactive(op,g);
                string temp=Path.Combine(d,"FariwalkFPS-rollback-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                int done=0;
                try{
                    for(int i=0;i<count;i++)File.Copy(files[i]+Suffix,Path.Combine(temp,names[i]));
                    for(int i=0;i<count;i++){
                        File.Replace(Path.Combine(temp,names[i]),files[i],Path.Combine(temp,"modified-"+names[i]));
                        done++;
                    }
                    Need(Enumerable.Range(0,count).All(i=>Hash(files[i])==originals[i]),"Rollback verification failed.");
                    File.Move(h,Path.Combine(temp,Helper));
                    File.Move(receipt,Path.Combine(temp,Receipt));
                } catch {
                    if(File.Exists(Path.Combine(temp,Helper))&&!File.Exists(h))File.Move(Path.Combine(temp,Helper),h);
                    for(int i=done-1;i>=0;i--)File.Replace(Path.Combine(temp,"modified-"+names[i]),files[i],null);
                    throw;
                }
                for(int i=0;i<count;i++)File.Delete(files[i]+Suffix);
                Directory.Delete(temp,true);
                Console.WriteLine("Original game files restored."); return 0;
            }
            if(count==0){
                Need(!files.Any(f=>File.Exists(f+Suffix))&&!File.Exists(h),"Other patch or partial install found. No changes were made. See Recovery in README.");
                Need(files.Select(Hash).SequenceEqual(originals),"Unsupported or modified game build. No changes were made. See Recovery in README.");
                if(op=="check"){Console.WriteLine("Compatible: unmodified Windows Steam build of v1.6.");return 0;}
            }
            Inactive(op,g);
            string sourceHelper=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Helper);
            Need(File.Exists(sourceHelper),"Missing bundled camera helper. Extract the complete archive.");
            string scratch=Path.Combine(d,"FariwalkFPS-stage-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            int installed=0;
            bool hx=false, cleanup=false;
            bool upgrade=count>0;
            var inputs=files.Select((f,i)=>i<count?f+Suffix:f).ToArray();
            var expected=files.Select((f,i)=>i<count?installedHashes[i]:originals[i]).ToArray();
            var replaceBackups=files.Select((f,i)=>i<count?Path.Combine(scratch,"previous-"+names[i]):f+Suffix).ToArray();
            string previousHelper=Path.Combine(scratch,"previous-"+Helper);
            string phase="preparation";
            try {
                var stage=names.Select(n=>Path.Combine(scratch,n)).ToArray();
                string ph=Path.Combine(scratch,Helper), pr=Path.Combine(scratch,Receipt);
                File.Copy(sourceHelper,ph);
                PatchCam(inputs[0],ph,stage[0]); PatchSword(inputs[1],stage[1]); DialoguePatch.Apply(inputs[2],stage[2]);
                var hashes=stage.Select(Hash).Concat(new[]{Hash(ph)}).ToArray();
                File.WriteAllLines(pr,new[]{ReceiptPrefix+InstallerVersion}.Concat(hashes));
                Inactive(op,g);
                Need(files.Select(Hash).SequenceEqual(expected) && inputs.Select(Hash).SequenceEqual(originals),"Game files changed during preparation.");
                phase=Helper;
                if(upgrade){
                    Need(File.Exists(h) && Hash(h)==installedHashes[count] &&
                        File.Exists(receipt) && File.ReadAllLines(receipt).SequenceEqual(priorReceipt),
                        "The existing installation changed during preparation.");
                    File.Replace(ph,h,previousHelper);
                } else {
                    Need(!File.Exists(receipt),"The installation changed during preparation.");
                    File.Move(ph,h);
                }
                hx=true;
                for(int i=0;i<files.Length;i++){
                    phase=names[i];
                    File.Replace(stage[i],files[i],replaceBackups[i]);
                    installed++;
                }
                phase="verification";
                Need(files.Concat(new[]{h}).Select(Hash).SequenceEqual(hashes) &&
                    files.Select(f=>Hash(f+Suffix)).SequenceEqual(originals),"Installation verification failed.");
                phase=Receipt;
                if(upgrade)File.Replace(pr,receipt,Path.Combine(scratch,"previous-"+Receipt));else File.Move(pr,receipt);
                cleanup=true;
            } catch(Exception failure) {
                try{
                    for(int i=installed-1;i>=0;i--)File.Replace(replaceBackups[i],files[i],null);
                    if(hx){if(upgrade)File.Replace(previousHelper,h,null);else File.Delete(h);}
                    cleanup=true;
                } catch(Exception e) {
                    throw new IOException("Automatic recovery failed. Keep the saved files at: "+scratch,e);
                }
                throw new IOException("Failed during "+phase+". Previous files restored: "+failure.Message,failure);
            } finally {if(cleanup){try {Directory.Delete(scratch,true);}catch(IOException){}catch(UnauthorizedAccessException){}}}
            Console.WriteLine(upgrade?"Updated from v"+priorVersion+" to v"+InstallerVersion+". No manual rollback needed.":"Installed all three fixes. Press Enter to advance dialogue.");
            return 0;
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