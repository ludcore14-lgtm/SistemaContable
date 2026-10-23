using FastReport;
using FastReport.Export.PdfSimple;
using FastReport.Utils;
using System.Drawing;
namespace SistemaContable.Api.Services.Reportes;

public sealed record DatosRecetario(string Empresa,string Paciente,string Responsable,string Fecha,string Profesional,string Indicaciones,string Recetario,string Graduacion,string Firmante,string Colegiado,string Logo="",string Firma="",string Sello="");
public static class RecetarioFastReport
{
 public static Report PlantillaTermica(){
  var r=new Report();var p=new ReportPage{Name="TratamientoTermico",PaperWidth=80,PaperHeight=300,UnlimitedHeight=true,PrintOnRollPaper=true,LeftMargin=4,RightMargin=4,TopMargin=4,BottomMargin=4};r.Pages.Add(p);
  foreach(var nombre in new[]{"Empresa","Paciente","Responsable","Fecha","Profesional","Indicaciones","Recetario","Graduacion","Firmante","Colegiado"})r.Dictionary.Parameters.Add(new FastReport.Data.Parameter{Name=nombre,DataType=typeof(string)});
  float ancho=Units.Millimeters*72;
  var cab=new ReportTitleBand{Name="Encabezado",Height=26};p.ReportTitle=cab;
  cab.Objects.Add(new TextObject{Name="Titulo",Text="TRATAMIENTO",Width=ancho,Height=24,Font=new Font("Arial",11,FontStyle.Bold),HorzAlign=HorzAlign.Center});
  var banda=new DataBand{Name="EmpresaBanda",RowCount=1,Height=22,CanGrow=true,CanBreak=true};p.Bands.Add(banda);
  banda.Objects.Add(new TextObject{Name="EmpresaTexto",Text="[Empresa]",Width=ancho,Height=20,Font=new Font("Arial",10,FontStyle.Bold),CanGrow=true,CanBreak=true});
  BandBase ultima=banda;
  void Campo(string nombre,string texto,bool bold=false){
   var hija=new ChildBand{Name=nombre+"Banda",Height=24,CanGrow=true,CanBreak=true};
   ultima.Child=hija;ultima=hija;
   hija.Objects.Add(new TextObject{Name=nombre+"Texto",Text=texto,Top=3,Width=ancho,Height=20,Font=new Font("Arial",9,bold?FontStyle.Bold:FontStyle.Regular),CanGrow=true,CanBreak=true});
  }
  Campo("Paciente","Paciente: [Paciente]");Campo("Responsable","Responsable: [Responsable]");Campo("Fecha","Fecha: [Fecha]");Campo("Profesional","Profesional: [Profesional]");
  Campo("RecetarioTitulo","Tratamiento indicado",true);Campo("Recetario","[Recetario]");Campo("IndicacionesTitulo","Indicaciones y seguimiento",true);Campo("Indicaciones","[Indicaciones]");Campo("Graduacion","[Graduacion]");
  var firma=new ReportSummaryBand{Name="FirmasBanda",Height=110,CanBreak=false};p.ReportSummary=firma;
  firma.Objects.Add(new PictureObject{Name="Firma",Top=4,Width=ancho/2,Height=55,SizeMode=System.Windows.Forms.PictureBoxSizeMode.Zoom});
  firma.Objects.Add(new PictureObject{Name="Sello",Left=ancho/2,Top=4,Width=ancho/2,Height=55,SizeMode=System.Windows.Forms.PictureBoxSizeMode.Zoom});
  firma.Objects.Add(new TextObject{Name="FirmanteTexto",Text="[Firmante]",Top=62,Width=ancho,Height=20,Font=new Font("Arial",8),CanGrow=true});
  firma.Objects.Add(new TextObject{Name="ColegiadoTexto",Text="Colegiado: [Colegiado]",Top=86,Width=ancho,Height=20,Font=new Font("Arial",8),CanGrow=true});
  return r;
 }
 public static Report PlantillaBase(){
  var r=new Report();var p=new ReportPage{Name="Recetario",PaperWidth=210,PaperHeight=297,LeftMargin=15,RightMargin=15,TopMargin=15,BottomMargin=15};r.Pages.Add(p);
  foreach(var nombre in new[]{"Empresa","Paciente","Responsable","Fecha","Profesional","Indicaciones","Recetario","Graduacion","Firmante","Colegiado"})r.Dictionary.Parameters.Add(new FastReport.Data.Parameter{Name=nombre,DataType=typeof(string)});
  void Texto(BandBase banda,string nombre,string texto,float x,float y,float w,float h,float size=11,bool bold=false,bool crecer=false){banda.Objects.Add(new TextObject{Name=nombre,Text=texto,Left=x,Top=y,Width=w,Height=h,Font=new Font("Arial",size,bold?FontStyle.Bold:FontStyle.Regular),CanGrow=crecer,CanBreak=true});}
  void Imagen(BandBase banda,string nombre,float x,float y,float w,float h){banda.Objects.Add(new PictureObject{Name=nombre,Left=x,Top=y,Width=w,Height=h,SizeMode=System.Windows.Forms.PictureBoxSizeMode.Zoom});}
  var cab=new ReportTitleBand{Name="Encabezado",Height=205};p.ReportTitle=cab;
  Imagen(cab,"Logo",0,0,65,60);Texto(cab,"EmpresaTexto","[Empresa]",80,15,600,32,17,true);
  Texto(cab,"Titulo","Recetario",0,75,680,28,16,true);
  Texto(cab,"PacienteTexto","Paciente: [Paciente]",0,110,680,23);
  Texto(cab,"ResponsableTexto","Responsable: [Responsable]",0,137,680,23);
  Texto(cab,"FechaTexto","Fecha: [Fecha]",0,164,220,23);Texto(cab,"ProfesionalTexto","Profesional: [Profesional]",225,164,455,23);
  var indic=new DataBand{Name="IndicacionesBanda",RowCount=1,Height=65,CanGrow=true,CanBreak=true};p.Bands.Add(indic);
  Texto(indic,"IndicacionesTitulo","Indicaciones",0,0,680,24,12,true);Texto(indic,"IndicacionesTexto","[Indicaciones]",0,30,680,28,11,false,true);
  var receta=new ChildBand{Name="TratamientoBanda",Height=75,CanGrow=true,CanBreak=true};indic.Child=receta;
  Texto(receta,"RecetarioTitulo","Recetario",0,8,680,24,12,true);Texto(receta,"RecetarioTexto","[Recetario]",0,38,680,28,11,false,true);
  var optica=new ChildBand{Name="GraduacionBanda",Height=75,CanGrow=true,CanBreak=true};receta.Child=optica;
  Texto(optica,"GraduacionTitulo","Graduación y lentes",0,8,680,24,12,true);Texto(optica,"GraduacionTexto","[Graduacion]",0,38,680,28,11,false,true);
  var firmas=new ReportSummaryBand{Name="FirmasBanda",Height=150,CanBreak=false};p.ReportSummary=firmas;
  Imagen(firmas,"Firma",0,25,210,85);Imagen(firmas,"Sello",230,25,140,85);
  Texto(firmas,"FirmanteTexto","[Firmante]",0,120,450,23);Texto(firmas,"ColegiadoTexto","Colegiado: [Colegiado]",455,120,225,23);
  return r;
 }
 public static byte[] Generar(string plantilla,DatosRecetario d){
  using var r=new Report();r.Load(plantilla);
  var valores=new Dictionary<string,string>{{"Empresa",d.Empresa},{"Paciente",d.Paciente},{"Responsable",d.Responsable},{"Fecha",d.Fecha},{"Profesional",d.Profesional},{"Indicaciones",d.Indicaciones},{"Recetario",d.Recetario},{"Graduacion",d.Graduacion},{"Firmante",d.Firmante},{"Colegiado",d.Colegiado}};
  foreach(var valor in valores)r.SetParameterValue(valor.Key,valor.Value);
  if(r.FindObject("GraduacionBanda") is BandBase optica)optica.Visible=!string.IsNullOrWhiteSpace(d.Graduacion);
  if(r.FindObject("ColegiadoTexto") is TextObject colegiado)colegiado.Visible=!string.IsNullOrWhiteSpace(d.Colegiado);
  var imagenes=new List<Image>();
  try{
   foreach(var (nombre,url) in new[]{("Logo",d.Logo),("Firma",d.Firma),("Sello",d.Sello)})if(r.FindObject(nombre) is PictureObject picture){if(string.IsNullOrEmpty(url)){picture.Visible=false;continue;}var coma=url.IndexOf(',');if(coma<0)throw new InvalidOperationException("Imagen inválida del recetario.");using var ms=new MemoryStream(Convert.FromBase64String(url[(coma+1)..]));using var original=Image.FromStream(ms);var imagen=new Bitmap(original);imagenes.Add(imagen);picture.Image=imagen;}
   r.Prepare();using var salida=new MemoryStream();using var pdf=new PDFSimpleExport();r.Export(pdf,salida);return salida.ToArray();
  }finally{foreach(var imagen in imagenes)imagen.Dispose();}
 }
}
