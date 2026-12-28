program DerivedManaged;
{ The program of npas's check of a Pascal class derived from a class of the native core with a field of a custom managed
  record (tests\PascalExecution\Program.cs; TO-DO-PAS "Platform: A Class's Managed Fields Initialized by the Platform When
  Its Object Is Made"): the platform begins the field when the object is made, before the constructor runs, and ends it
  when the object is freed, as for a class under TObject; such a field was refused before the platform began it. }
uses
  System.IO, System.Text;

type
  TR = record
    N: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;

  TUpper = class(TextWriter)
  public
    R: TR;
    constructor Create;
    procedure Write(Value: Char); override;
    function get_Encoding: Encoding; override;
  end;

class operator TR.Initialize(out R: TR);
begin
  R.N := 42;
  System.WriteLn('Init');
end;

class operator TR.Finalize(var R: TR);
begin
  System.WriteLn('Fin ', R.N);
end;

constructor TUpper.Create;
begin
  System.WriteLn('Create ', R.N);
end;

procedure TUpper.Write(Value: Char);
begin
  System.Write(UpCase(Value));
end;

function TUpper.get_Encoding: Encoding;
begin
  Result := nil;
end;

var
  U: TUpper;
begin
  U := TUpper.Create;
  U.WriteLine('abc');
  U.Free;
  System.WriteLn('end');
end.
