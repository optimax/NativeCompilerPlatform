program DerivedCore;
{ The program of npas's check of a Pascal class derived from a class of the native core (tests\PascalExecution\Program.cs;
  TO-DO-PAS "Native Pascal: A Pascal Class Derived From a C# Class" and the tasks of its constructors and overrides;
  Documents\architecture\pascal-csharp-across-draft.md, section 8.13): TUpper = class(System.IO.TextWriter) overrides
  Write(Char) and get_Encoding, and the core's WriteLine(string) reaches its Write through the base; its constructor calls
  none of TextWriter's, whose protected constructor of no parameters runs first. }
uses
  System.IO, System.Text;

type
  TUpper = class(TextWriter)
  public
    Count: Integer;
    Prefix: string;
    constructor Create(const APrefix: string);
    procedure Write(Value: Char); override;
    function get_Encoding: Encoding; override;
  end;

constructor TUpper.Create(const APrefix: string);
begin
  Prefix := APrefix;
end;

procedure TUpper.Write(Value: Char);
begin
  Inc(Count);
  System.Write(UpCase(Value));
end;

function TUpper.get_Encoding: Encoding;
begin
  Result := nil;
end;

var
  U: TUpper;
begin
  U := TUpper.Create('upper');
  U.WriteLine('abc');
  U.Write('d');
  WriteLn;
  WriteLn(U.Prefix, ' ', U.Count, ' ', U.ClassName, ' ', U.ClassParent.ClassName);
  U.Free;
end.
