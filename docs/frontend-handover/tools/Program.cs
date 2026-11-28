using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
var root=Path.GetFullPath(args[0]);var app=Path.Combine(root,"fyp_Humrah");
var trees=Directory.GetFiles(app,"*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("\\obj\\")&&!p.Contains("\\bin\\")).Select(p=>CSharpSyntaxTree.ParseText(File.ReadAllText(p),new CSharpParseOptions(LanguageVersion.Preview),p)).ToList();
trees.Add(CSharpSyntaxTree.ParseText("global using System;global using System.Linq;global using System.Collections.Generic;global using System.Threading;global using System.Threading.Tasks;global using Microsoft.AspNetCore.Http;global using Microsoft.AspNetCore.Builder;global using Microsoft.Extensions.DependencyInjection;global using Microsoft.Extensions.Configuration;global using Microsoft.Extensions.Logging;global using Microsoft.AspNetCore.Hosting;global using Microsoft.Extensions.Hosting;",new CSharpParseOptions(LanguageVersion.Preview)));
var refs=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Concat(Directory.GetFiles(Path.Combine(app,"bin/Release/net10.0"),"*.dll").Where(p=>Path.GetFileName(p)!="fyp_Humrah.dll")).Distinct().Select(p=>MetadataReference.CreateFromFile(p));
var compilation=CSharpCompilation.Create("HumrahContract",trees,refs,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
var classes=trees.SelectMany(t=>t.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()).Select(c=>(Syntax:c,Model:compilation.GetSemanticModel(c.SyntaxTree))).Select(x=>(x.Syntax,x.Model,Symbol:x.Model.GetDeclaredSymbol(x.Syntax)!)).ToList();
var schemas=new Dictionary<string,object?>();var active=new HashSet<string>();
object? Attrs(ISymbol symbol)=>symbol.GetAttributes().Select(a=>new{attribute=a.AttributeClass?.Name,arguments=a.ConstructorArguments.Select(v=>v.Value?.ToString()).ToArray()}).ToArray();
string Name(ITypeSymbol t)=>t.Name+(t is INamedTypeSymbol n&&n.TypeArguments.Length>0?"Of"+string.Join("And",n.TypeArguments.Select(Name)):"");
object? Schema(ITypeSymbol? t,int depth=0)
{
 if(t==null)return new{type="object",description="Response shape must be confirmed from implementation."};
 if(t is INamedTypeSymbol nullable&&nullable.OriginalDefinition.SpecialType==SpecialType.System_Nullable_T)return new Dictionary<string,object?>{{"allOf",new[]{Schema(nullable.TypeArguments[0],depth)}},{"nullable",true}};
 if(t is IArrayTypeSymbol arr){if(arr.ElementType.SpecialType==SpecialType.System_Byte)return new{type="string",format="byte",description="Base64 encoded bytes"};return new{type="array",items=Schema(arr.ElementType,depth+1)};}
 if(t.SpecialType==SpecialType.System_String)return new{type="string"};
 if(t.SpecialType==SpecialType.System_Boolean)return new{type="boolean"};
 if(t.SpecialType is SpecialType.System_Int16 or SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Byte)return new{type="integer",format=t.SpecialType==SpecialType.System_Int64?"int64":"int32"};
 if(t.SpecialType is SpecialType.System_Double or SpecialType.System_Single or SpecialType.System_Decimal)return new{type="number",format=t.SpecialType==SpecialType.System_Decimal?"decimal":"double"};
 if(t.Name=="Guid")return new{type="string",format="uuid"};if(t.Name is "DateTime" or "DateTimeOffset")return new{type="string",format="date-time"};if(t.Name=="DateOnly")return new{type="string",format="date"};if(t.Name=="TimeOnly")return new{type="string",format="time"};
 if(t.Name=="IFormFile")return new{type="string",format="binary"};if(t.Name=="CancellationToken")return null;
 if(t.TypeKind==TypeKind.Enum)return new{type="integer",description="Internal enum; endpoint maps this result to HTTP responses.",@enum=t.GetMembers().OfType<IFieldSymbol>().Where(f=>f.HasConstantValue).Select(f=>f.ConstantValue).ToArray()};
 if(t is INamedTypeSymbol generic && generic.TypeArguments.Length>0){if(generic.Name is "Task" or "ValueTask")return Schema(generic.TypeArguments[0],depth);if(generic.Name.Contains("Dictionary"))return new{type="object",additionalProperties=Schema(generic.TypeArguments.Last(),depth+1)};if(generic.AllInterfaces.Any(i=>i.Name=="IEnumerable")||generic.Name is "IEnumerable" or "IQueryable")return new{type="array",items=Schema(generic.TypeArguments[0],depth+1)};}
 if(t.SpecialType==SpecialType.System_Object)return new{type="object",description="Dynamic object; see the documented operation-specific response."};
 string key=Name(t);if(t.IsAnonymousType)key="Anonymous"+Math.Abs(t.ToDisplayString().GetHashCode());
 if(!schemas.ContainsKey(key)&&!active.Contains(key)){
  active.Add(key);var properties=new Dictionary<string,object?>();var required=new List<string>();
  for(ITypeSymbol? current=t;current is INamedTypeSymbol named&&named.SpecialType!=SpecialType.System_Object;current=named.BaseType){foreach(var p in current.GetMembers().OfType<IPropertySymbol>().Where(p=>p.DeclaredAccessibility==Accessibility.Public&&!p.IsStatic)){
   string json=char.ToLowerInvariant(p.Name[0])+p.Name[1..];if(properties.ContainsKey(json))continue;
   var attributes=p.GetAttributes();if(attributes.Any(a=>a.AttributeClass?.Name=="JsonIgnoreAttribute"))continue;
   var shape=Schema(p.Type,depth+1);var element=JsonSerializer.SerializeToElement(shape);var prop=element.ValueKind==JsonValueKind.Object?JsonSerializer.Deserialize<Dictionary<string,object?>>(element.GetRawText())!:new Dictionary<string,object?>();
   prop["x-csharp-type"]=p.Type.ToDisplayString();if(p.NullableAnnotation==NullableAnnotation.Annotated)prop["nullable"]=true;
   foreach(var a in attributes){var an=a.AttributeClass?.Name;var values=a.ConstructorArguments;if(an=="RequiredAttribute")required.Add(json);if(an is "MaxLengthAttribute" or "StringLengthAttribute")prop[an=="MaxLengthAttribute"&&p.Type is not IArrayTypeSymbol&&p.Type.SpecialType!=SpecialType.System_String?"maxItems":"maxLength"]=values.FirstOrDefault().Value;if(an=="MinLengthAttribute")prop["minLength"]=values.FirstOrDefault().Value;if(an=="RangeAttribute"&&values.Length>=2){prop["minimum"]=values[0].Value;prop["maximum"]=values[1].Value;}if(an=="EmailAddressAttribute")prop["format"]="email";if(an=="CompareAttribute")prop["x-equals-field"]=values.FirstOrDefault().Value?.ToString();if(an=="PakistaniEmergencyPhoneAttribute")prop["description"]="Pakistani emergency phone validation applies.";}
   properties[json]=prop;
  }}
  schemas[key]=new Dictionary<string,object?>{{"type","object"},{"properties",properties},{"required",required.Distinct().ToArray()},{"x-csharp-type",t.ToDisplayString()}};active.Remove(key);
 }
 return new Dictionary<string,object?>{{"$ref","#/components/schemas/"+key}};
}
ITypeSymbol? Unwrap(ITypeSymbol? t)=>t is INamedTypeSymbol n&&n.Name is "Task" or "ValueTask"&&n.TypeArguments.Length==1?n.TypeArguments[0]:t;
IMethodSymbol? ResolveCall(InvocationExpressionSyntax call,SemanticModel model){var symbol=model.GetSymbolInfo(call).Symbol as IMethodSymbol;if(symbol?.ContainingType.TypeKind==TypeKind.Interface){foreach(var item in classes){if(item.Symbol.AllInterfaces.Any(i=>SymbolEqualityComparer.Default.Equals(i,symbol.ContainingType))&&item.Symbol.FindImplementationForInterfaceMember(symbol) is IMethodSymbol impl)return impl;}}return symbol;}
object? Response(ExpressionSyntax? expr,SemanticModel model,int depth=0)
{
 if(expr==null||depth>5)return null;
 if(expr is AwaitExpressionSyntax a)return Response(a.Expression,model,depth+1);
 var type=Unwrap(model.GetTypeInfo(expr).Type);
 if(type!=null&&type.SpecialType!=SpecialType.System_Object&&type.Name is not "IActionResult" and not "ActionResult" and not "Task")return Schema(type);
 if(expr is InvocationExpressionSyntax call){var method=ResolveCall(call,model);if(method!=null){foreach(var syntax in method.DeclaringSyntaxReferences.Select(x=>x.GetSyntax()).OfType<MethodDeclarationSyntax>()){
 var m=compilation.GetSemanticModel(syntax.SyntaxTree);if(syntax.ExpressionBody!=null)return Response(syntax.ExpressionBody.Expression,m,depth+1);
 foreach(var ret in syntax.DescendantNodes().OfType<ReturnStatementSyntax>().Reverse()){var shape=Response(ret.Expression,m,depth+1);if(shape!=null)return shape;}
 }}}
 if(expr is IdentifierNameSyntax ident){var local=model.GetSymbolInfo(ident).Symbol;var declaration=local?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as VariableDeclaratorSyntax;if(declaration?.Initializer!=null)return Response(declaration.Initializer.Value,model,depth+1);}
 return type!=null?Schema(type):null;
}
string? Template(AttributeSyntax a)=>a.ArgumentList?.Arguments.FirstOrDefault()?.Expression is LiteralExpressionSyntax l?l.Token.ValueText:null;
string AttrName(AttributeSyntax a)=>a.Name.ToString().Split('.').Last().Replace("Attribute","");
var operations=new List<object>();foreach(var item in classes.Where(x=>x.Syntax.Identifier.Text.EndsWith("Controller"))){var cls=item.Syntax;var model=item.Model;var attrs=cls.AttributeLists.SelectMany(x=>x.Attributes).ToArray();string prefix=attrs.Where(a=>AttrName(a)=="Route").Select(Template).FirstOrDefault()??"";
 foreach(var method in cls.Members.OfType<MethodDeclarationSyntax>()){
 var ma=method.AttributeLists.SelectMany(x=>x.Attributes).ToArray();foreach(var verb in ma.Where(a=>new[]{"HttpGet","HttpPost","HttpPut","HttpPatch","HttpDelete","HttpHead","HttpOptions"}.Contains(AttrName(a)))){
 string leaf=Template(verb)??"",route=leaf.StartsWith('/')||leaf.StartsWith("~/")?leaf.TrimStart('~','/'):(prefix+"/"+leaf).Trim('/');route=route.Replace("[controller]",cls.Identifier.Text.Replace("Controller","")).Replace("[action]",method.Identifier.Text);
 route=System.Text.RegularExpressions.Regex.Replace(route,@"\{(\w+):(?:regex\([^}]+\)|\w+)\}","{$1}");
 var parameters=new List<object>();object? body=null;string? bodyType=null;bool multipart=false;
 foreach(var param in method.ParameterList.Parameters){var symbol=model.GetDeclaredSymbol(param)!;var t=symbol.Type;if(t.Name=="CancellationToken")continue;var pa=param.AttributeLists.SelectMany(x=>x.Attributes).Select(AttrName).ToArray();string name=param.Identifier.Text;bool path=route.Contains("{"+name+"}");bool primitive=t.SpecialType!=SpecialType.None||t is INamedTypeSymbol nn&&nn.OriginalDefinition.SpecialType==SpecialType.System_Nullable_T||t.Name=="Guid";
 if(pa.Contains("FromBody")||pa.Contains("FromForm")||!path&&!pa.Contains("FromQuery")&&!primitive){body=Schema(t);bodyType=t.Name;multipart=pa.Contains("FromForm")||t.Name=="IFormFile";if(t.Name=="IFormFile")body=new{type="object",properties=new Dictionary<string,object?>{{name,new{type="string",format="binary"}}},required=new[]{name}};}
 else parameters.Add(new{name,@in=path?"path":"query",required=path||(!param.Default?.Value.IsKind(SyntaxKind.NullLiteralExpression)??false),schema=Schema(t),defaultExpression=param.Default?.Value.ToString()});
 }
 var successes=new List<object>();var errors=new HashSet<int>();foreach(var call in method.DescendantNodes().OfType<InvocationExpressionSyntax>()){
 var name=(call.Expression as IdentifierNameSyntax)?.Identifier.Text??(call.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.Text??"";
 if(new[]{"Ok","CreatedAtAction","Created","Accepted","NoContent","File","Content"}.Contains(name)){
 int code=name is "CreatedAtAction" or "Created"?201:name=="Accepted"?202:name=="NoContent"?204:200;ExpressionSyntax? expression=call.ArgumentList.Arguments.LastOrDefault()?.Expression;object? shape=name=="NoContent"?null:Response(expression,model);if(name=="File")shape=new{type="string",format="binary"};if(name=="Content")shape=new{type="string"};successes.Add(new{status=code,schema=shape,sourceExpression=expression?.ToString(),mediaType=name=="File"?"application/octet-stream":name=="Content"?"text/html":"application/json"});}
 if(new[]{"BadRequest","Unauthorized","Forbidden","NotFound","Conflict"}.Contains(name))errors.Add(name switch{"BadRequest"=>400,"Unauthorized"=>401,"Forbidden"=>403,"NotFound"=>404,_=>409});
 }
 if(successes.Count==0){foreach(var call in method.DescendantNodes().OfType<InvocationExpressionSyntax>()){var sym=ResolveCall(call,model);if(sym?.ContainingNamespace.ToDisplayString().Contains("Services")==true){var shape=Response(call,model);if(shape!=null){successes.Add(new{status=200,schema=shape,sourceExpression=call.ToString(),mediaType="application/json"});break;}}}}
 var auth=!(attrs.Concat(ma).Any(a=>AttrName(a)=="AllowAnonymous"))&&(attrs.Concat(ma).Any(a=>AttrName(a)=="Authorize"));
 operations.Add(new{method=AttrName(verb).Replace("Http","").ToUpperInvariant(),path="/"+route,operationId=cls.Identifier.Text+"_"+method.Identifier.Text,controller=cls.Identifier.Text,action=method.Identifier.Text,authenticated=auth,parameters,requestBody=body,requestType=bodyType,multipart,successes,errors=errors.Order().ToArray(),source=Path.GetRelativePath(root,method.SyntaxTree.FilePath).Replace('\\','/'),line=method.GetLocation().GetLineSpan().StartLinePosition.Line+1,sourceCode=method.ToString()});
 }
 }}
var output=new{generatedOn="2026-11-28",operations,schemas};Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"contracts-source.json"),JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine($"Extracted {operations.Count} endpoints and {schemas.Count} schemas; no backend execution or data mutations.");
