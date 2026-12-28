program HelpersNearest;

// Several class helpers of one class in scope, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Two Class Helpers of
// One Class in Scope"): a member two helpers give alike is the nearest helper's, the one Delphi applies: of a unit's own
// helpers the last declared, then those of its implementation's uses clause, then its interface's, each clause's last
// unit first, though another of its units uses that one; a method's, a property's, a class method's and a bare name's in
// a descendant's method alike.

{$APPTYPE CONSOLE}

uses
  HelperNearBase, HelperNearA, HelperNearB, HelperNearC, HelperNearD, HelperNearE, HelperNearF;

type
  TFirst = class helper for TFoo
    procedure Go;
    function GetP: Integer;
    class function Name: string;
    property P: Integer read GetP;
  end;
  TSecond = class helper for TFoo
    procedure Go;
    function GetP: Integer;
    class function Name: string;
    property P: Integer read GetP;
  end;
  TBar = class(TFoo)
    procedure Run;
  end;

procedure TFirst.Go; begin WriteLn('First.Go'); end;
function TFirst.GetP: Integer; begin Result := 1; end;
class function TFirst.Name: string; begin Result := 'First.Name'; end;
procedure TSecond.Go; begin WriteLn('Second.Go'); end;
function TSecond.GetP: Integer; begin Result := 2; end;
class function TSecond.Name: string; begin Result := 'Second.Name'; end;

procedure TBar.Run;
begin
  Write('Bar: ');
  Go;
end;

var
  F: TFoo;
  B: TBar;

begin
  F := TFoo.Create;
  F.Go;
  WriteLn(F.P);
  WriteLn(TFoo.Name);
  CallBase(F);
  CallA(F);
  CallC(F);
  CallD(F);
  CallE(F);
  CallF(F);
  F.Free;
  B := TBar.Create;
  B.Run;
  B.Go;
  B.Free;
end.

(* Output:
Second.Go
2
Second.Name
Base: Base.Go
A: A.Go
C: A.Go
D: B.Go
E: B.Go
F: A.Go
Bar: Second.Go
Second.Go
*)
