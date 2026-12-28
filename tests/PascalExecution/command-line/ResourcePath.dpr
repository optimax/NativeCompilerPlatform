program ResourcePath;

(* npas's -R and --resource-path (TO-DO-PAS "npas: Resources of {$R} Directives"): the file of a resource directive found in
   a resource folder, after the program's own, and a name without an extension a .res file's, as dcc64 finds them. The
   directive names Greeting, which resources\Greeting.res is. *)

{$APPTYPE CONSOLE}
{$R Greeting}

uses
  System.SysUtils, System.Classes;

var
  Stream: TResourceStream;
  Bytes: TBytes;
begin
  Stream := TResourceStream.Create(HInstance, 'GREETING', PChar(10));
  try
    SetLength(Bytes, Stream.Size);
    Stream.ReadBuffer(Bytes[0], Stream.Size);
    Writeln(TEncoding.ASCII.GetString(Bytes));
  finally
    Stream.Free;
  end;
end.
