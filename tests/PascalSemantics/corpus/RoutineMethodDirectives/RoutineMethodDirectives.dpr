program RoutineMethodDirectives;

{$APPTYPE CONSOLE}

// A method's directive on a routine outside types, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: E2070 for
// dispid or virtual After a Program's Routine, as dcc64", its probes): E2070 "Unknown directive" at it, by dcc64's rule
// for errors close together, skipped with its semicolon, the directives after it read on; its argument (dispid 1,
// message 5) then read among the declarations, "Declaration expected" where that rule does not leave it out; a nested
// routine's and a forward routine's too. dcc64's lines. Written for these checks.

procedure P1; dispid 1;
begin
end;

procedure P2; virtual;
begin
end;

procedure P3; dynamic; stdcall;
begin
end;

procedure P4; stdcall; override;
begin
end;

procedure P5; abstract;
begin
end;

procedure P6; message 5;
begin
end;

procedure P7; reintroduce; final; static;
begin
end;

function F1: Integer; virtual;
begin
  Result := 0;
end;

procedure P8;
  dispid
  1
  ;
begin
end;

procedure P9; dispid           123;
begin
end;

procedure P10; forward;
procedure P10; virtual;
begin
end;

procedure Outer;
  procedure Inner; virtual;
  begin
  end;
begin
  Inner;
end;

procedure P11; virtual
begin
end;

begin
  P1; P2; P3; P4; P5; P6; P7; F1; P8; P9; P10; Outer; P11;
end.
