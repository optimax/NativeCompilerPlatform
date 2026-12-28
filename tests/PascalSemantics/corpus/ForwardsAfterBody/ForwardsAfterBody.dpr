program ForwardsAfterBody;

{$APPTYPE CONSOLE}

// Forward declarations written after their routine's body, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: E2065 for
// a Forward Declaration Written After Its Routine's Body"): E2004, and the declaration kept as a routine of no name that
// waits for its body, E2065 named '.1', '.2' on the line of its forward directive, with its scope's other routines never
// implemented, in their order. Each scope numbers its routines of no name as they are declared, from 1: the program, and
// each routine; a routine's body refused (E2004) takes a number, a variable, a constant or a type refused none, nor a
// forward declaration repeating one that waits for its body, which waits with it under its name. A body after a forward
// declaration of no name is refused. A forward declaration of a name a variable has is one of no name too. dcc64's lines.
// Written for these checks.

var
  X: Integer;
  X: Integer;
const
  C = 1;
  C = 2;
type
  T = Integer;
  T = Byte;

procedure Q; forward;
procedure R; forward;
procedure R; forward;

procedure P1;
begin
end;
procedure P1; forward;

procedure P2(X: Integer);
begin
end;
procedure P2(X: Integer); forward;

procedure P3(X: Integer); overload;
begin
end;
procedure P3(X: string); overload;
begin
end;
procedure P3(X: string); overload; forward;

procedure P4; forward;
procedure P4;
begin
end;
procedure P4; forward;

function F5: Integer;
begin
  Result := 0;
end;
function F5: Byte; forward;

procedure P6;
begin
end;
procedure P6; stdcall; forward;

procedure P7;
begin
end;
procedure P7(X: Integer); forward;

procedure P8;
begin
end;
procedure P8; forward;
procedure P8;
begin
end;
procedure P8;
  forward;

procedure Outer1;
  procedure N1;
  begin
  end;
  procedure N1; forward;
begin
end;

procedure Outer2;
  procedure N2;
  begin
  end;
  procedure N2;
  begin
  end;
  procedure N2; forward;
begin
end;

procedure Outer3;
var
  L: Integer;
  L: Integer;
  procedure N3;
  begin
  end;
  procedure N3; forward;
begin
end;

var
  V: Integer;
procedure V; forward;

procedure S; forward;

begin
  P1;
end.
