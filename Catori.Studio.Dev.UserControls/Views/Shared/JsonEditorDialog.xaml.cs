using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using CatoriShared.Hotspots;
namespace ViewDesignerUserControls.Views.Shared;

public partial class JsonEditorDialog:Window
{
 readonly JsonNode _root;readonly string _initialRaw;readonly List<Action> _committers=[];
 public string EditedJson{get;private set;}
 public JsonEditorDialog(string? json,string? title=null)
 {
  InitializeComponent();if(!string.IsNullOrWhiteSpace(title))Title=title;string source=string.IsNullOrWhiteSpace(json)?"{}":json;
  try{_root=JsonNode.Parse(source)??new JsonObject();_initialRaw=_root.ToJsonString(Options);}
  catch(JsonException){_root=new JsonObject();_initialRaw=source;ValidationText.Text="The original value was invalid JSON. Correct it in Raw JSON.";}
  EditedJson=_initialRaw;RawJsonTextBox.Text=_initialRaw;BuildRoot(_root);
 }
 void BuildRoot(JsonNode node){if(node is JsonObject o)BuildObject(DynamicFieldsPanel,o);else if(node is JsonArray a)DynamicFieldsPanel.Children.Add(BuildArray(a));else AddRaw(node);}
 void BuildObject(Panel panel,JsonObject obj)
 {
  foreach(var property in obj.ToList())
  {
   if(property.Value is JsonObject child){var body=new StackPanel{Margin=new Thickness(8)};BuildObject(body,child);panel.Children.Add(new Expander{Header=property.Key,Content=body,IsExpanded=true,Margin=new Thickness(0,3,0,3)});}
   else AddProperty(panel,obj,property.Key,property.Value);
  }
  if(obj.Count==0)panel.Children.Add(new TextBlock{Text="(empty object)",FontStyle=FontStyles.Italic,Margin=new Thickness(4)});
 }
 void AddProperty(Panel panel,JsonObject owner,string name,JsonNode? value)
 {
  var row=new Grid{Margin=new Thickness(0,3,0,3)};row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(180)});row.ColumnDefinitions.Add(new ColumnDefinition());
  row.Children.Add(new TextBlock{Text=name,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4)});FrameworkElement editor;
  if(StudioJsonEditor.TryGetEnum(name,out var choices))editor=EnumEditor(owner,name,value,choices);
  else if(value is JsonArray array)editor=BuildArray(array);
  else if(value is JsonValue scalar&&scalar.TryGetValue<bool>(out bool flag)){var check=new CheckBox{IsChecked=flag,Margin=new Thickness(4)};_committers.Add(()=>owner[name]=check.IsChecked==true);editor=check;}
  else if(IsNumber(value))editor=NumberEditor(value!.ToString(),text=>owner[name]=JsonNode.Parse(text));
  else{var box=new TextBox{Text=value?.ToString()??"",Margin=new Thickness(2)};_committers.Add(()=>owner[name]=string.IsNullOrEmpty(box.Text)&&value==null?null:box.Text);editor=box;}
  Grid.SetColumn(editor,1);row.Children.Add(editor);panel.Children.Add(row);
 }
 FrameworkElement EnumEditor(JsonObject owner,string name,JsonNode? value,IReadOnlyList<string> choices)
 {
  var combo=new ComboBox{ItemsSource=choices,Margin=new Thickness(2)};bool numeric=IsNumber(value);
  if(numeric&&int.TryParse(value?.ToString(),out int i)&&i>=0&&i<choices.Count)combo.SelectedIndex=i;else combo.SelectedItem=value?.ToString();if(combo.SelectedIndex<0)combo.SelectedIndex=0;
  _committers.Add(()=>owner[name]=numeric?combo.SelectedIndex:combo.SelectedItem?.ToString());return combo;
 }
 FrameworkElement NumberEditor(string initial,Action<string> commit)
 {
  var panel=new DockPanel();var box=new TextBox{Text=initial,Margin=new Thickness(2)};var buttons=new StackPanel{Orientation=Orientation.Horizontal};
  foreach(int delta in new[]{-1,1}){var button=new Button{Content=delta<0?"−":"+",Width=28,Margin=new Thickness(2)};button.Click+=(_,_)=>{if(decimal.TryParse(box.Text,out decimal n))box.Text=(n+delta).ToString(System.Globalization.CultureInfo.InvariantCulture);};buttons.Children.Add(button);}
  DockPanel.SetDock(buttons,Dock.Right);panel.Children.Add(buttons);panel.Children.Add(box);_committers.Add(()=>commit(box.Text));return panel;
 }
 FrameworkElement BuildArray(JsonArray array)
 {
  var outer=new StackPanel();var rows=new StackPanel();outer.Children.Add(rows);
  void AddRow(JsonNode? node)
  {
   var border=new Border{BorderBrush=System.Windows.Media.Brushes.SlateGray,BorderThickness=new Thickness(1),Margin=new Thickness(0,3,0,3),Padding=new Thickness(5)};var dock=new DockPanel();
   var delete=new Button{Content="Delete",Width=60,Margin=new Thickness(5,0,0,0)};DockPanel.SetDock(delete,Dock.Right);dock.Children.Add(delete);FrameworkElement content;
   if(node is JsonObject obj){var body=new StackPanel();BuildObject(body,obj);content=new Expander{Header="Object item",Content=body,IsExpanded=true};}
   else if(node is JsonArray nested)content=BuildArray(nested);
   else if(node is JsonValue scalar&&scalar.TryGetValue<bool>(out bool flag)){var check=new CheckBox{IsChecked=flag};_committers.Add(()=>Replace(array,node,check.IsChecked==true));content=check;}
   else if(IsNumber(node))content=NumberEditor(node!.ToString(),text=>Replace(array,node,JsonNode.Parse(text)));
   else{var box=new TextBox{Text=node?.ToString()??""};_committers.Add(()=>Replace(array,node,box.Text));content=box;}
   dock.Children.Add(content);border.Child=dock;rows.Children.Add(border);delete.Click+=(_,_)=>{array.Remove(node);rows.Children.Remove(border);};
  }
  foreach(var item in array.ToList())AddRow(item);var add=new Button{Content="Add",Width=70,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,5,0,0)};
  add.Click+=(_,_)=>{var node=ArrayDefault(array.FirstOrDefault());array.Add(node);AddRow(node);};outer.Children.Add(add);return outer;
 }
 static JsonNode ArrayDefault(JsonNode? sample)
 {
  if(sample is JsonObject obj){var result=new JsonObject();foreach(var p in obj)result[p.Key]=Default(p.Value);return result;}
  return Default(sample)??JsonValue.Create("")!;
 }
 static JsonNode? Default(JsonNode? n)=>n switch{JsonObject=>new JsonObject(),JsonArray=>new JsonArray(),JsonValue v when v.TryGetValue<bool>(out _)=>JsonValue.Create(false),JsonValue when IsNumber(n)=>JsonValue.Create(0),_=>JsonValue.Create("")};
 static void Replace(JsonArray array,JsonNode? oldValue,JsonNode? value){int i=array.IndexOf(oldValue);if(i>=0)array[i]=value;}
 void AddRaw(JsonNode node){var box=new TextBox{Text=node.ToJsonString(Options),AcceptsReturn=true,MinHeight=100};DynamicFieldsPanel.Children.Add(box);_committers.Add(()=>EditedJson=Format(box.Text));}
 void Ok_Click(object sender,RoutedEventArgs e)
 {
  try{ValidationText.Text="";if(RawJsonTextBox.Text!=_initialRaw)EditedJson=Format(RawJsonTextBox.Text);else{foreach(var commit in _committers)commit();if(_root is JsonObject or JsonArray)EditedJson=_root.ToJsonString(Options);}DialogResult=true;}
  catch(Exception ex)when(ex is JsonException or FormatException){ValidationText.Text=$"Invalid JSON value: {ex.Message}";}
 }
 void Cancel_Click(object sender,RoutedEventArgs e)=>DialogResult=false;
 static bool IsNumber(JsonNode? n)=>n is JsonValue v&&(v.TryGetValue<int>(out _)||v.TryGetValue<long>(out _)||v.TryGetValue<double>(out _)||v.TryGetValue<decimal>(out _));
 static string Format(string json)=>JsonNode.Parse(json)?.ToJsonString(Options)??"null";static readonly JsonSerializerOptions Options=new(){WriteIndented=true};
}
public static class StudioJsonEditor
{
 static readonly Dictionary<string,IReadOnlyList<string>> Enums=new(StringComparer.OrdinalIgnoreCase){{"ActionType",Enum.GetNames<HotspotActionType>()}};
 public static void RegisterEnum(string propertyName,IEnumerable<string> values)=>Enums[propertyName]=values.ToArray();
 internal static bool TryGetEnum(string name,out IReadOnlyList<string> values)=>Enums.TryGetValue(name,out values!);
 public static bool TryEdit(Window? owner,string? json,out string editedJson,string title="JSON Editor"){var dialog=new JsonEditorDialog(json,title){Owner=owner};bool ok=dialog.ShowDialog()==true;editedJson=ok?dialog.EditedJson:json??"";return ok;}
}
