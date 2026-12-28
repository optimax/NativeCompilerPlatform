program AnonymousOpenArrayCaptures;
{ An open array parameter around an anonymous method, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: An Outer
  Routine's Open Array Parameter in a Nested Routine", its probes): an anonymous method cannot capture a const, value or
  var open array parameter, nor an array of const, E2555 at its name, its length and High included; a routine nested in
  the anonymous method's routine can use it. dcc64 reports E2555 only in the first anonymous method that has one (the
  corpus's AnonymousCaptureOrder), Consts' here; each other routine alone in a program has its E2555 too (the task's
  probes). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure Consts(const A: array of Integer);
var
  P: TProc;
  procedure Nested;
  begin
    WriteLn(A[0], Length(A));
  end;
begin
  P := procedure
    begin
      WriteLn(A[0]);
    end;
  Nested;
end;

procedure Values(A: array of Integer);
var
  F: TFunc<Integer>;
begin
  F := function: Integer
    begin
      Result := Length(A);
    end;
end;

procedure Vars(var A: array of string);
var
  F: TFunc<Integer>;
begin
  F := function: Integer
    begin
      Result := High(A);
    end;
end;

procedure Items(const A: array of const);
var
  P: TProc;
begin
  P := procedure
    begin
      WriteLn(A[0].VType);
    end;
end;

procedure Chars(const A: array of Char);
var
  P: TProc;
  S: string;
begin
  P := procedure
    begin
      S := A;
    end;
end;

begin
end.
