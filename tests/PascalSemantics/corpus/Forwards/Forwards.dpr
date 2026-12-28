program Forwards;
{ Declarations and their bodies (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): a class declared forward and never
  completed (E2086), an abstract method with a body (E2136), a heading of other parameters after a forward one (E2267, then
  E2065 for the forward one), a function declared without its result (E2023), a method and a forward routine never implemented (E2065), a
  forward routine bound to a library by an external heading (Pause), and in the unit Tools a routine implemented in the
  short form and others bound to a library (its errors in ForwardsInUnit). Written for these checks. }

uses
  Tools;

type
  TNode = class;
  TTree = class;

  TNode = class
    Next: TNode;
    procedure Visit;
    procedure Leave;
    procedure Check; virtual; abstract;
    function Depth: Integer;
  end;

procedure Later(X: Integer); forward;
procedure Never; forward;
procedure Pause(Milliseconds: Cardinal); stdcall; forward;

procedure TNode.Visit;
begin
  Later(Twice(Scaled(1, 2, 3)));
  Pause(Differs(4));
end;

procedure Pause; external 'kernel32.dll' name 'Sleep';

procedure TNode.Check;
begin
end;

function TNode.Depth: Integer;
begin
  Result := 0;
end;

procedure Later(X: string);
begin
end;

function NoType;
begin
end;

begin
end.
