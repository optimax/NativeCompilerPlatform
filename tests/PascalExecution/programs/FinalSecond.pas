unit FinalSecond;
{ A unit that uses FinalFirst, which FinalizationEnd.dpr, FinalizationHalt.dpr and FinalizationRaise.dpr use (TO-DO-PAS
  "Native Pascal: Finalization Sections, ParamStr and Untyped Places"): initialized after FinalFirst and finalized
  before it; its finalization calls an anonymous method and sets ExitCode to NextCode where that is above 0, which the
  program then returns, and calls Halt(-NextCode) where it is below. }

interface

var
  NextCode: Integer;

implementation

uses
  FinalFirst;

type
  TShow = reference to procedure(const S: string);

var
  Show: TShow;

initialization
  Note('FinalSecond initialized');

finalization
  NoteCode('FinalSecond finalized, ExitCode', ExitCode);
  Show := procedure(const S: string)
    begin
      Note(S + ' from an anonymous method');
    end;
  Show('FinalSecond');
  Show := nil;
  if NextCode < 0 then
  begin
    NoteCode('FinalSecond halts with', -NextCode);
    Halt(-NextCode);
  end;
  if NextCode > 0 then
    ExitCode := NextCode;
end.
