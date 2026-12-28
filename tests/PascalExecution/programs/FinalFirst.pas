unit FinalFirst;
{ A unit with initialization and finalization sections, which FinalizationEnd.dpr, FinalizationHalt.dpr and
  FinalizationRaise.dpr use (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped Places"): its
  finalization runs last of the sections, after that of FinalSecond, which uses it, and shows ExitCode as it is then;
  its class's class destructor after it, the class used. }

interface

type
  TNoted = class
  public
    class destructor Destroy;
  end;

procedure Note(const S: string);
procedure NoteCode(const S: string; Code: Integer);

implementation

var
  Notes: Integer;

procedure Note(const S: string);
begin
  Inc(Notes);
  WriteLn(Notes, ' ', S);
end;

procedure NoteCode(const S: string; Code: Integer);
begin
  Inc(Notes);
  WriteLn(Notes, ' ', S, ' ', Code);
end;

class destructor TNoted.Destroy;
begin
  Note('TNoted''s class destructor');
end;

initialization
  Note('FinalFirst initialized');
  TNoted.Create.Free;

finalization
  NoteCode('FinalFirst finalized, ExitCode', ExitCode);
end.
