unit MainBlockCapturesSection;

{ A unit of MainBlockCaptures whose initialization and finalization sections declare inline variables that anonymous
  methods capture; its Hook holds one of the program's block, which its finalization calls after the program's end. }

interface

uses
  System.SysUtils, MainBlockCapturesLog;

var
  Hook: TProc;
  SG: TR;

implementation

var
  SH: TR;
  SectHook: TProc;

initialization
  try
    Note('sect init' + IntToStr(SG.V));
    var L: TR;
    var T: string := 'sect';
    Note('sect declared' + IntToStr(L.V));
    SectHook := procedure
      begin
        Note('secthook L' + IntToStr(L.V) + ' ' + T);
      end;
    SectHook;
    L.V := L.V + 1;
    Show('sect initialization');
  except
    on E: Exception do WriteLn('Exception ', E.ClassName, ': ', E.Message);
  end;

finalization
  try
    Note('sect fin' + IntToStr(SH.V));
    var K: TR;
    var I: IInterface := TNoisy.Create('sect');
    var P: TProc := procedure
      begin
        Note('sectfin K' + IntToStr(K.V) + ' I' + IntToStr(Ord(I <> nil)));
      end;
    P();
    if Assigned(Hook) then
      Hook;
    SectHook;
    Show('sect finalization');
  except
    on E: Exception do WriteLn('Exception ', E.ClassName, ': ', E.Message);
  end;
end.
