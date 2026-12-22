using System;
namespace UnityEngine {
public struct Vector3 { public float x,y,z; public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;} public float sqrMagnitude {get{return x*x+y*y+z*z;}} public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);} public static Vector3 operator-(Vector3 a,Vector3 b){return a+b*-1;} public static Vector3 operator*(Vector3 a,float k){return new Vector3(a.x*k,a.y*k,a.z*k);} }
public class Transform {public Transform parent; Vector3 local; public Vector3 position { get{return parent==null?local:parent.position+local;} set{local=parent==null?value:value-parent.position;} } public bool IsChildOf(Transform p){for(var t=this;t!=null;t=t.parent)if(t==p)return true;return false;} }
public enum CollisionFlags { Sides=1 }
public class CharacterController { public Transform transform=new Transform(); public int calls; public CollisionFlags Move(Vector3 d){calls++;transform.position+=d;return CollisionFlags.Sides;} }
public class Camera {public Transform transform=new Transform(); public static event Action<Camera> onPreCull,onPostRender; public void Pre(){if(onPreCull!=null)onPreCull(this);} public void Post(){if(onPostRender!=null)onPostRender(this);} }
public static class Time {public static float time,fixedTime,fixedDeltaTime=.02f;}
public static class Mathf {public static float Clamp01(float x){return Math.Max(0,Math.Min(1,x));}}
}
public class Test {
static void Near(float got,float want){if(Math.Abs(got-want)>0.0002f)throw new Exception(got+" != "+want);}
static void Main(){
var p=new UnityEngine.CharacterController(); var c=new UnityEngine.Camera(); c.transform.parent=p.transform;
c.transform.position=new UnityEngine.Vector3(0,2,0);
UnityEngine.Time.fixedTime=1f;
var flag=FariwalkCamera.Move(p,new UnityEngine.Vector3(.2f,.02f,0),c);
if(p.calls!=1 || flag!=UnityEngine.CollisionFlags.Sides)throw new Exception("physics changed");
UnityEngine.Time.time=1f;c.Pre();Near(c.transform.position.x,0f);Near(c.transform.position.y,2.02f);Near(p.transform.position.x,.2f);c.Post();Near(c.transform.position.x,.2f);
UnityEngine.Time.time=1.01f;c.Pre();Near(c.transform.position.x,.1f);c.Post();Near(c.transform.position.x,.2f);
UnityEngine.Time.time=1.03f;c.Pre();Near(c.transform.position.x,.2f);c.Post();
UnityEngine.Time.time=1.01f; var other=new UnityEngine.Camera();other.Pre();Near(c.transform.position.x,.2f);other.Post();
p.transform.position=new UnityEngine.Vector3(4,0,0);c.Pre();Near(c.transform.position.x,4f);c.Post();
UnityEngine.Time.fixedTime=2f; UnityEngine.Time.time=2.01f;FariwalkCamera.Move(p,new UnityEngine.Vector3(1,0,0),c);c.Pre();Near(c.transform.position.x,5f); c.Post();
UnityEngine.Time.fixedTime=2.02f; UnityEngine.Time.time=2.025f;FariwalkCamera.Move(p,new UnityEngine.Vector3(),c);c.Pre();Near(c.transform.position.x,5f);c.Post();
Console.WriteLine("PASS: physics flags/one move, interpolated horizontal render, vertical unchanged, camera restored, no stale/foreign/teleport/stationary offset");
}}
