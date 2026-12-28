program IntfCastError;
{ An `as` with an interface the object does not give, in a program without SysUtils: runtime error 228, as Delphi's. }
type
  IFirst = interface
    ['{0E1D2C3B-4A59-4687-9706-A5B4C3D2E1F0}']
    procedure First;
  end;

  ISecond = interface
    ['{1F2E3D4C-5B6A-4798-8817-B6C5D4E3F201}']
    procedure Second;
  end;

  TFirst = class(TInterfacedObject, IFirst)
  public
    procedure First;
  end;

procedure TFirst.First;
begin
  WriteLn('first');
end;

var
  A: IFirst;
  B: ISecond;
begin
  A := TFirst.Create;
  A.First;
  B := A as ISecond;
  WriteLn('not reached');
end.
(* Output:
first
Runtime error 228 at 00007FF78196F917
*)
(* ExitCode: 228 *)
