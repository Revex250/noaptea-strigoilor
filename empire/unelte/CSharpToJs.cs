// C# -> JavaScript for the game core. Every numeric result keeps its C# type (int, uint, float32), so both versions play identically.
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax; using System.Text; using SK=Microsoft.CodeAnalysis.CSharp.SyntaxKind;
var files=args.Skip(1).ToArray(); var trees=files.Select(f=>CSharpSyntaxTree.ParseText(File.ReadAllText(f),path:f)).ToArray();
var rt=Path.GetDirectoryName(typeof(object).Assembly.Location); var refs=Directory.GetFiles(rt,"System*.dll").Append(rt+"/mscorlib.dll").Append(rt+"/netstandard.dll").Where(f=>{try{System.Reflection.AssemblyName.GetAssemblyName(f);return true;}catch{return false;}}).Select(f=>MetadataReference.CreateFromFile(f));
var comp=CSharpCompilation.Create("x",trees,refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)); foreach(var d in comp.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error)) Console.WriteLine(d);
var lits=new SortedSet<string>(); var o=new StringBuilder(); var types=trees.SelectMany(t=>t.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>()).ToList();
foreach(var e in types.OfType<EnumDeclarationSyntax>()){ var m=comp.GetSemanticModel(e.SyntaxTree); var s=m.GetDeclaredSymbol(e); o.Append($"const {s.Name}={{{string.Join(",",s.GetMembers().OfType<IFieldSymbol>().Where(f=>f.HasConstantValue).Select(f=>f.Name+":"+f.ConstantValue))}}};\n"); }
// classes without static dependencies first, Database last: it is filled by its static constructor
foreach(var c in types.OfType<TypeDeclarationSyntax>()) new Tr(comp.GetSemanticModel(c.SyntaxTree),lits).Class(c,o);
foreach(var c in types.OfType<TypeDeclarationSyntax>().OrderBy(c=>c.Identifier.Text=="Database"?0:1)) o.Append($"{c.Identifier.Text}.$static();\n");
o.Append("export {"+string.Join(",",types.Select(t=>t.Identifier.Text))+"};\n"); File.WriteAllText(args[0],File.ReadAllText("rt.js")+o); File.WriteAllLines("literals.txt",lits.Select(l=>l.Replace("\n","\\n"))); Console.WriteLine($"{types.Count} types, {o.Length/1024} KB, {lits.Count} literals");

class Tr{
 SemanticModel M; SortedSet<string> L; HashSet<ISymbol> outs=new(SymbolEqualityComparer.Default); int tmp; bool gen;
 public Tr(SemanticModel m,SortedSet<string> l){M=m;L=l;}
 static Exception No(SyntaxNode n)=>new Exception($"unsupported {n.Kind()}: {n.ToString()[..Math.Min(90,n.ToString().Length)]}");
 ITypeSymbol Ty(ExpressionSyntax e){var i=M.GetTypeInfo(e);return i.Type;}
 static bool Is(ITypeSymbol t,SpecialType s)=>t!=null&&t.SpecialType==s; static bool Int(ITypeSymbol t)=>t!=null&&(t.SpecialType is SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_SByte||t.TypeKind==TypeKind.Enum); static bool Flt(ITypeSymbol t)=>Is(t,SpecialType.System_Single); static bool U(ITypeSymbol t)=>Is(t,SpecialType.System_UInt32); static bool Str(ITypeSymbol t)=>Is(t,SpecialType.System_String);
 static bool Struct(ITypeSymbol t)=>t!=null&&t.TypeKind==TypeKind.Struct&&t.SpecialType==SpecialType.None&&t.Locations.Any(l=>l.IsInSource);
 static string N(string s)=>s is "in" or "with" or "var" or "delete" or "new" or "function" or "let" or "default" or "eval" or "arguments"?s+"$":s;
 string Name(IMethodSymbol m){ m=m.OriginalDefinition; if(m.ReducedFrom!=null)m=m.ReducedFrom; if(!m.Locations.Any(l=>l.IsInSource)) return m.Name; var all=m.ContainingType.GetMembers(m.Name).OfType<IMethodSymbol>().ToList(); if(all.Count<2) return N(m.Name); int k=all.FindIndex(x=>SymbolEqualityComparer.Default.Equals(x,m)); return m.Name+(k==0?"":"$"+k); }
 string Def(ITypeSymbol t){ if(Is(t,SpecialType.System_Boolean))return "false"; if(t.SpecialType is SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_UInt32||Int(t))return "0"; if(Struct(t))return $"new {t.Name}(0,0)"; return "null"; }
 string Arr(ITypeSymbol el,string n){ string k=el.TypeKind==TypeKind.Enum?"Int32Array":el.SpecialType switch{SpecialType.System_Single=>"Float32Array",SpecialType.System_Int32=>"Int32Array",SpecialType.System_SByte=>"Int8Array",SpecialType.System_Byte=>"Uint8Array",SpecialType.System_Boolean=>"Uint8Array",SpecialType.System_Double=>"Float64Array",_=>null}; return k!=null?$"new {k}({n})":$"$arr({n},()=>{Def(el)})"; }

 public void Class(TypeDeclarationSyntax c,StringBuilder o){
  var s=M.GetDeclaredSymbol(c); o.Append($"class {s.Name}{{\n"); var inst=new StringBuilder(); var stat=new StringBuilder(); string body="",pars=""; int nctor=c.Members.OfType<ConstructorDeclarationSyntax>().Count(k=>!k.Modifiers.Any(SK.StaticKeyword)); if(nctor>1)throw No(c); string scon="";
  foreach(var m in c.Members) switch(m){
   case BaseFieldDeclarationSyntax f: { bool st=f.Modifiers.Any(SK.StaticKeyword)||f.Modifiers.Any(SK.ConstKeyword); foreach(var v in f.Declaration.Variables){ var fs=M.GetDeclaredSymbol(v); var ft=fs is IFieldSymbol q?q.Type:((IEventSymbol)fs).Type; string val=v.Initializer!=null?Init(v.Initializer.Value,ft):Def(ft); (st?stat:inst).Append($"{(st?s.Name:"this")}.{fs.Name}={val};"); } break; }
   case ConstructorDeclarationSyntax k: if(k.Modifiers.Any(SK.StaticKeyword)) scon=Block(k.Body); else { pars=Pars(k.ParameterList.Parameters); body=Block(k.Body); } break;
   case PropertyDeclarationSyntax p: { var g=p.AccessorList.Accessors.First(a=>a.Keyword.IsKind(SK.GetKeyword)); o.Append($"get {p.Identifier.Text}(){Block(g.Body)}\n"); break; }
   case MethodDeclarationSyntax d: { var ms=M.GetDeclaredSymbol(d); gen=d.Body!=null&&d.Body.DescendantNodes().OfType<YieldStatementSyntax>().Any(); outs.Clear(); var op=d.ParameterList.Parameters.Where(p=>p.Modifiers.Any(SK.OutKeyword)).ToList(); foreach(var p in op)outs.Add(M.GetDeclaredSymbol(p)); string b=d.Body!=null?Block(d.Body):$"{{return {E(d.ExpressionBody.Expression)};}}"; if(op.Count>0)b="{let "+string.Join(",",op.Select(p=>N(p.Identifier.Text)))+";"+b[1..]; o.Append($"{(ms.IsStatic?"static ":"")}{(gen?"*":"")}{Name(ms)}({Pars(d.ParameterList.Parameters)}){b}\n"); outs.Clear(); break; }
   case BaseTypeDeclarationSyntax: break; default: throw No(m);
  }
  o.Append($"constructor({pars}){{{inst}{(body==""?"":body[1..^1])}}}\n"); if(s.TypeKind==TypeKind.Struct) o.Append($"$c(){{return new {s.Name}({string.Join(",",s.GetMembers().OfType<IFieldSymbol>().Select(f=>"this."+f.Name))});}}\n"); o.Append($"static $static(){{{stat}{(scon==""?"":scon[1..^1])}}}\n}}\n"); }
 string Pars(SeparatedSyntaxList<ParameterSyntax> ps)=>string.Join(",",ps.Select(p=>(p.Modifiers.Any(SK.OutKeyword)?"$":p.Modifiers.Any(SK.ParamsKeyword)?"...":"")+N(p.Identifier.Text)+(p.Default!=null?"="+E(p.Default.Value):"")));
 string Init(ExpressionSyntax e,ITypeSymbol t){ if(e is InitializerExpressionSyntax i&&t is IArrayTypeSymbol a) return ArrInit(i,a.ElementType); return V(e,t); }
 string ArrInit(InitializerExpressionSyntax i,ITypeSymbol el){ var x="["+string.Join(",",i.Expressions.Select(v=>V(v,el)))+"]"; var k=Arr(el,"0"); return k.StartsWith("new ")?k[4..].Split('(')[0]+".from("+x+")":x; }
 // a value stored in a variable, field or list: converts and copies structs
 string V(ExpressionSyntax e,ITypeSymbol to){ var t=Ty(e); var s=E(e); if(Struct(t)&&e is not(ObjectCreationExpressionSyntax or InvocationExpressionSyntax)) return s+".$c()"; return Conv(s,t,to,e); }
 string Conv(string s,ITypeSymbol t,ITypeSymbol to,ExpressionSyntax e){ if(to==null||t==null)return s; if(Flt(to)&&!Flt(t)&&!M.GetConstantValue(e).HasValue)return $"$f({s})"; return s; }

 // ---------------------------------------------------------------- statements
 string Block(BlockSyntax b)=>"{"+string.Concat(b.Statements.Select(St))+"}";
 string St(StatementSyntax s){ switch(s){
  case BlockSyntax b:return Block(b); case EmptyStatementSyntax:return ";"; case ExpressionStatementSyntax x:return E(x.Expression)+";"; case BreakStatementSyntax:return "break;"; case ContinueStatementSyntax:return "continue;"; case CheckedStatementSyntax c:return Block(c.Block);
  case LocalDeclarationStatementSyntax l:return Decl(l.Declaration)+";";
  case ReturnStatementSyntax r:return r.Expression==null?"return;":$"return {V(r.Expression,Ret(r))};";
  case YieldStatementSyntax y:return $"yield {E(y.Expression)};"; case ThrowStatementSyntax t:return $"throw new Error({E(((ObjectCreationExpressionSyntax)t.Expression).ArgumentList.Arguments[0].Expression)});";
  case IfStatementSyntax i:return $"if({E(i.Condition)}){St(i.Statement)}"+(i.Else!=null?$"else {St(i.Else.Statement)}":"");
  case WhileStatementSyntax w:return $"while({E(w.Condition)}){St(w.Statement)}";
  case ForStatementSyntax f:return $"for({(f.Declaration!=null?Decl(f.Declaration):string.Join(",",f.Initializers.Select(E)))};{(f.Condition!=null?E(f.Condition):"")};{string.Join(",",f.Incrementors.Select(E))}){St(f.Statement)}";
  case ForEachStatementSyntax f:{ var t=Ty(f.Expression); string src=E(f.Expression); if(t.Name=="Dictionary")src=$"$ent({src})"; return $"for(const {N(f.Identifier.Text)} of {src}){St(f.Statement)}"; }
  } throw No(s); }
 ITypeSymbol Ret(SyntaxNode n){ foreach(var a in n.Ancestors()){ if(a is LambdaExpressionSyntax)return null; if(a is MethodDeclarationSyntax m)return M.GetDeclaredSymbol(m).ReturnType; if(a is PropertyDeclarationSyntax p)return M.GetDeclaredSymbol(p).Type; } return null; }
 string Decl(VariableDeclarationSyntax d)=>(d.Parent is LocalDeclarationStatementSyntax{IsConst:true}?"const ":"let ")+string.Join(",",d.Variables.Select(v=>{var t=((ILocalSymbol)M.GetDeclaredSymbol(v)).Type;return N(v.Identifier.Text)+(v.Initializer!=null?"="+Init(v.Initializer.Value,t):"");}));

 // ---------------------------------------------------------------- expressions
 string Wrap(string s,ITypeSymbol t)=>Flt(t)?$"$f({s})":U(t)?$"(({s})>>>0)":Is(t,SpecialType.System_Int32)?$"(({s})|0)":$"({s})";
 string Lit(string v){ if(v.Length>1&&v.Any(char.IsLetter)&&(v.Contains(' ')||char.IsUpper(v[0]))){L.Add(v);return "$t("+Q(v)+")";} return Q(v); }
 static string Q(string v)=>System.Text.Json.JsonSerializer.Serialize(v,new System.Text.Json.JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
 public string E(ExpressionSyntax e){
  switch(e){
  case ParenthesizedExpressionSyntax p:return "("+E(p.Expression)+")";
  case LiteralExpressionSyntax l:{ var v=l.Token.Value; if(l.IsKind(SK.NullLiteralExpression))return "null"; if(v is bool b)return b?"true":"false"; if(v is string s)return Lit(s); if(v is float f)return ((double)f).ToString("R",System.Globalization.CultureInfo.InvariantCulture); if(v is double d)return d.ToString("R",System.Globalization.CultureInfo.InvariantCulture); return Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture); }
  case IdentifierNameSyntax id:{ var s=M.GetSymbolInfo(id).Symbol; if(s is IFieldSymbol or IPropertySymbol or IEventSymbol) return (s.IsStatic?s.ContainingType.Name:"this")+"."+s.Name; if(s is INamedTypeSymbol)return s.Name; if(s is IMethodSymbol m)return $"{(m.IsStatic?m.ContainingType.Name:"this")}.{Name(m)}"; return N(id.Identifier.Text); }
  case ThisExpressionSyntax:return "this";
  case PrefixUnaryExpressionSyntax u:{ var t=Ty(e); if(u.IsKind(SK.PreIncrementExpression)||u.IsKind(SK.PreDecrementExpression)) return u.OperatorToken.Text+E(u.Operand); if(u.IsKind(SK.LogicalNotExpression))return "!"+E(u.Operand); return Int(t)?"("+u.OperatorToken.Text+E(u.Operand)+"|0)":"("+u.OperatorToken.Text+E(u.Operand)+")"; }
  case PostfixUnaryExpressionSyntax u:return E(u.Operand)+u.OperatorToken.Text;
  case ConditionalExpressionSyntax c:{ var t=M.GetTypeInfo(c).ConvertedType; return $"({E(c.Condition)}?{V(c.WhenTrue,t)}:{V(c.WhenFalse,t)})"; }
  case CastExpressionSyntax c:{ var to=Ty(c); var fr=Ty(c.Expression); var s=E(c.Expression); if(Flt(to))return Flt(fr)?s:$"$f({s})"; if(U(to))return $"(({s})>>>0)"; if(to.SpecialType==SpecialType.System_SByte)return $"(({s})<<24>>24)"; if(to.SpecialType==SpecialType.System_Byte)return $"(({s})&255)"; if(Int(to)&&!Int(fr))return $"$i({s})"; return s; }
  case BinaryExpressionSyntax b:return Bin(b);
  case AssignmentExpressionSyntax a:return Asg(a);
  case ElementAccessExpressionSyntax x:{ var t=Ty(x.Expression); var k=E(x.ArgumentList.Arguments[0].Expression); return t.Name=="Dictionary"?$"$get({E(x.Expression)},{k})":$"{E(x.Expression)}[{k}]"; }
  case MemberAccessExpressionSyntax m:{ var s=M.GetSymbolInfo(m).Symbol; if(s is IFieldSymbol{HasConstantValue:true} cf&&!cf.Locations.Any(l=>l.IsInSource)){ if(cf.ContainingType.Name=="Math")return "Math.PI"; if(Equals(cf.ConstantValue,float.MaxValue))return "3.4028234663852886e38"; } if(s.IsStatic&&s is IFieldSymbol or IPropertySymbol)return s.ContainingType.Name+"."+s.Name; if(s is INamedTypeSymbol||s is INamespaceSymbol)return s.Name; var ct=s.ContainingType; if(s.Name is "Count" or "Length"&&!ct.Locations.Any(l=>l.IsInSource))return E(m.Expression)+(ct.Name is "Dictionary" or "HashSet"?".size":".length"); return E(m.Expression)+"."+(s is IMethodSymbol q?Name(q):s.Name); }
  case SimpleLambdaExpressionSyntax l:return $"({N(l.Parameter.Identifier.Text)}=>{(l.Body is BlockSyntax bb?Block(bb):E((ExpressionSyntax)l.Body))})";
  case ParenthesizedLambdaExpressionSyntax l:return $"(({Pars(l.ParameterList.Parameters)})=>{(l.Body is BlockSyntax b2?Block(b2):E((ExpressionSyntax)l.Body))})";
  case ArrayCreationExpressionSyntax a:{ var el=((IArrayTypeSymbol)Ty(a)).ElementType; return a.Initializer!=null?ArrInit(a.Initializer,el):Arr(el,E(a.Type.RankSpecifiers[0].Sizes[0])); }
  case ImplicitArrayCreationExpressionSyntax a:return ArrInit(a.Initializer,((IArrayTypeSymbol)Ty(a)).ElementType);
  case ObjectCreationExpressionSyntax n:return New(n); case InvocationExpressionSyntax i:return Call(i);
  } throw No(e); }

 string Bin(BinaryExpressionSyntax b){
  string l=E(b.Left),r=E(b.Right),op=b.OperatorToken.Text; var tl=Ty(b.Left); var tr=Ty(b.Right); var t=Ty(b);
  if(op is "=="or"!=")return $"({l}{op}={r})"; if(op is "&&"or"||"or"<"or">"or"<="or">=")return $"({l}{op}{r})"; if(op is "&"or"|"&&Is(t,SpecialType.System_Boolean))throw No(b);
  if(Str(t)&&op=="+")return $"({S(b.Left,l,tl)}+{S(b.Right,r,tr)})"; if(op=="*"&&Is(t,SpecialType.System_Int32))return $"Math.imul({l},{r})"; if(op==">>"&&U(tl))return $"({l}>>>{r})"; return Wrap(l+op+r,t); }
 string S(ExpressionSyntax e,string s,ITypeSymbol t){ if(Str(t)||Is(t,SpecialType.System_Int32))return s; throw new Exception("string concat of "+t+" in "+e); }

 string Asg(AssignmentExpressionSyntax a){
  var sym=M.GetSymbolInfo(a.Left).Symbol; var t=Ty(a.Left); string op=a.OperatorToken.Text; if(a.Right is InitializerExpressionSyntax)throw No(a);
  if(sym is IEventSymbol ev)return $"{E(a.Left)}=$add({E(a.Left)},{E(a.Right)})";
  if(a.Left is ElementAccessExpressionSyntax x&&Ty(x.Expression).Name=="Dictionary"){ if(op!="=")throw No(a); return $"$set({E(x.Expression)},{E(x.ArgumentList.Arguments[0].Expression)},{V(a.Right,t)})"; }
  string l=E(a.Left),v; if(op=="=")v=V(a.Right,t); else { string o=op[..^1],r=E(a.Right); var tr=Ty(a.Right); if(Str(t))return $"{l}+={r}"; if(o==">>"&&U(t))v=$"({l}>>>{r})"; else if(Flt(t))v=$"$f({l}{o}{r})"; else if(U(t))v=$"(({l}{o}{r})>>>0)"; else if(Int(t))v=o=="*"?$"Math.imul({l},{r})":t.SpecialType==SpecialType.System_Byte?$"(({l}{o}{r})&255)":$"(({l}{o}{r})|0)"; else v=$"({l}{o}{r})"; 
   // float op int promotes to float, float op double is not used with compound assignment on ints
   if(Int(t)&&!Int(tr))throw No(a); }
  var res=$"{l}={v}"; if(sym is IParameterSymbol ps&&outs.Contains(ps))return $"${N(ps.Name)}({res})"; return a.Parent is ExpressionStatementSyntax or ForStatementSyntax?res:$"({res})"; }

 string New(ObjectCreationExpressionSyntax n){
  var t=(INamedTypeSymbol)Ty(n); var args=n.ArgumentList?.Arguments??default; string s;
  if(t.Locations.Any(l=>l.IsInSource)){ var c=(IMethodSymbol)M.GetSymbolInfo(n).Symbol; s=$"new {t.Name}({string.Join(",",args.Select((a,i)=>V(a.Expression,c.Parameters[i].Type)))})"; }
  else s=t.Name switch{"List"=>args.Count==0?"[]":$"Array.from({E(args[0].Expression)})","Dictionary"=>"new Map()","HashSet"=>"new Set()","Queue"=>"new $Queue()","Random"=>$"new $Random({E(args[0].Expression)})",_=>throw No(n)};
  if(n.Initializer!=null){ if(n.Initializer.IsKind(SK.CollectionInitializerExpression))throw No(n); string q="$o"+(++tmp); s=$"$init({s},{q}=>{{{string.Concat(n.Initializer.Expressions.Cast<AssignmentExpressionSyntax>().Select(a=>{var f=M.GetSymbolInfo(a.Left).Symbol;var ft=f is IFieldSymbol z?z.Type:((IPropertySymbol)f).Type;return $"{q}.{f.Name}={V(a.Right,ft)};";}))}}})"; }
  return s; }

 string Call(InvocationExpressionSyntax i){
  var m=(IMethodSymbol)M.GetSymbolInfo(i).Symbol; if(m==null)throw No(i); string A(int k){ var a=i.ArgumentList.Arguments[k]; if(a.RefKindKeyword.IsKind(SK.OutKeyword)){ var x=E(a.Expression); return $"$v=>{x}=$v"; } var pt=k<m.Parameters.Length?m.Parameters[k].Type:null; if(k>=m.Parameters.Length-1&&m.Parameters[^1].IsParams)pt=null; return V(a.Expression,pt); }
  string all=string.Join(",",Enumerable.Range(0,i.ArgumentList.Arguments.Count).Select(A)); if(i.ArgumentList.Arguments.Any(a=>a.NameColon!=null))throw No(i);
  var ma=i.Expression as MemberAccessExpressionSyntax; string obj=ma!=null?E(ma.Expression):"this"; bool src=m.OriginalDefinition.Locations.Any(l=>l.IsInSource)||m.ReducedFrom!=null&&m.ReducedFrom.Locations.Any(l=>l.IsInSource);
  if(m.MethodKind==MethodKind.DelegateInvoke)return $"{E(i.Expression)}({all})"; if(m.ReducedFrom!=null)return $"{m.ContainingType.Name}.{Name(m)}({obj},{all})"; if(src)return (m.IsStatic?m.ContainingType.Name:obj)+"."+Name(m)+"("+all+")";
  var ct=m.ContainingType; string C=ct.Name; if(ct.TypeKind==TypeKind.Enum||C=="Enum"){ var et=Ty(ma.Expression); return $"$name({et.Name},{obj})"; }
  if(C=="Math"){ string f=m.Name switch{"Min"=>"Math.min","Max"=>"Math.max","Floor"=>"Math.floor","Sqrt"=>"Math.sqrt","Sin"=>"Math.sin","Cos"=>"Math.cos","Atan2"=>"Math.atan2","Abs"=>"Math.abs","Pow"=>"Math.pow","Round"=>"$round",_=>throw No(i)}; return f+"("+all+")"; }
  switch(C+"."+m.Name){
   case "Array.Clear":return $"{A(0)}.fill(0)"; case "List.Add":return $"{obj}.push({all})"; case "List.Find":return $"({obj}.find({all})??null)"; case "List.FindAll":return $"{obj}.filter({all})"; case "List.Exists":return $"{obj}.some({all})"; case "List.RemoveAt":return $"{obj}.splice({all},1)"; case "List.Insert":return $"{obj}.splice({A(0)},0,{A(1)})"; case "List.Remove":return $"$rem({obj},{all})"; case "List.RemoveAll":return $"$remAll({obj},{all})"; case "List.Clear":return $"$clear({obj})"; case "List.Reverse":return $"{obj}.reverse()"; case "List.Contains":return $"{obj}.includes({all})"; case "List.ToArray":return $"{obj}.slice()";
   case "Dictionary.TryGetValue":return $"$try({obj},{all})"; case "Dictionary.ContainsKey":return $"{obj}.has({all})"; case "Dictionary.Remove":return $"{obj}.delete({all})"; case "Dictionary.Clear":case "HashSet.Clear":return $"{obj}.clear()"; case "HashSet.Add":return $"$sadd({obj},{all})"; case "HashSet.Contains":return $"{obj}.has({all})";
   case "ICollection.Add":return $"{obj}.push({all})"; case "Queue.Enqueue":return $"{obj}.push({all})"; case "Queue.Dequeue":return $"{obj}.shift()"; case "Random.Next":return $"{obj}.Next({all})"; case "Random.NextDouble":return $"{obj}.NextDouble()"; case "String.ToLower":return $"$lower({obj})";
   case "BinaryWriter.Write":return $"{obj}.{m.Parameters[0].Type.Name}({all})"; } if(C=="BinaryReader")return $"{obj}.{m.Name}()"; throw No(i); }
}
