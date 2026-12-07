using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class IdentificadoresInstituciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoInstitucion",
                table: "Empresas",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");


            migrationBuilder.Sql(@"DECLARE @id uniqueidentifier,@nombre nvarchar(200),@codigo nvarchar(64),@base nvarchar(48),@c nchar(1),@i int;
DECLARE instituciones CURSOR LOCAL FAST_FORWARD FOR SELECT Id,Nombre FROM Empresas ORDER BY CreatedAtUtc,Id;
OPEN instituciones; FETCH NEXT FROM instituciones INTO @id,@nombre;
WHILE @@FETCH_STATUS=0 BEGIN
 SET @nombre=TRANSLATE(UPPER(@nombre),N'ÁÉÍÓÚÜÑ',N'AEIOUUN'); SET @base=N''; SET @i=1;
 WHILE @i<=LEN(@nombre) AND LEN(@base)<48 BEGIN
  SET @c=SUBSTRING(@nombre,@i,1);
  IF @c COLLATE Latin1_General_100_BIN2 LIKE '[A-Z0-9]' SET @base=@base+@c;
  ELSE IF LEN(@base)>0 AND RIGHT(@base,1)<>'-' SET @base=@base+'-';
  SET @i=@i+1;
 END;
 IF RIGHT(@base,1)='-' SET @base=LEFT(@base,LEN(@base)-1);
 IF LEN(@base)<2 SET @base='EMPRESA';
 SET @codigo=@base;
 IF EXISTS(SELECT 1 FROM Empresas WHERE CodigoInstitucion=@codigo AND Id<>@id)
  SET @codigo=@base+'-'+UPPER(LEFT(REPLACE(CONVERT(varchar(36),@id),'-',''),12));
 UPDATE Empresas SET CodigoInstitucion=@codigo WHERE Id=@id;
 FETCH NEXT FROM instituciones INTO @id,@nombre;
END; CLOSE instituciones; DEALLOCATE instituciones;");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_CodigoInstitucion",
                table: "Empresas",
                column: "CodigoInstitucion",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Empresas_CodigoInstitucion",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "CodigoInstitucion",
                table: "Empresas");
        }
    }
}
