program FileParameterErrors;

{ A value parameter of a file type and a function's result of one (TO-DO-PAS "Native Pascal: E2002 and E2024 for a File
  Value Parameter and a File Result"), on dcc64 37.0's lines: E2002 at the parameter's type, once for its names, of a
  routine, a method and its implementation's heading, a forward declaration and its body's heading (not the short one), a
  procedural type, a method pointer, a reference to type, a property's index, an anonymous method and a nested routine,
  the default value left unchecked; the parameter is a var one then, so a constant given it is E2197, a variable of
  another type E2033, and a var parameter's procedural type takes the routine and a reference to type the anonymous
  method; E2024 at the result's type, at the token after it of an anonymous method, which is in error then; a const, var
  or out parameter, an open array of files, a record holding a file and a static array of files by value and as a
  result are taken. }

type
  TF = file;
  TI = file of Integer;
  THolder = record
    F: Text;
  end;
  TA = array[0..1] of file;
  TP1 = procedure(F: Text);
  TP2 = function: TF;
  TR1 = reference to procedure(F: TI);
  TR2 = reference to function: Integer;
  TM1 = procedure(F: file) of object;
  TV = procedure(var F: Text);
  TR3 = reference to procedure(var F: Text);
  TC = class
    procedure M1(F: file);
    function M2: Text;
    procedure M3(const F: file; var G: Text; out H: TI);
    function GetP(var F: Text): Integer;
    property P[F: Text]: Integer read GetP;
  end;

procedure P1(F: Text);
begin
end;

procedure P2(F: file;
  G: TI;
  H: Text);
begin
end;

procedure P3(F,
  G: TF);
begin
end;

procedure P4(R: THolder; A: TA; B: array of Text);
begin
end;

procedure P5(F: System.file = nil);
begin
end;

procedure Fwd(F: Text); forward;

procedure Fwd(F: Text);
begin
end;

procedure Fwd2(F: Text); forward;

procedure Fwd2;
begin
end;

function F1: Text;
begin
end;

function F2: TF;
begin
end;

function F3: THolder;
begin
end;

function F4: TA;
begin
end;

procedure TC.M1(F: file);
begin
end;

function TC.M2: Text;
begin
end;

procedure TC.M3(const F: file; var G: Text; out H: TI);
begin
end;

function TC.GetP(var F: Text): Integer;
begin
  Result := 0;
end;

procedure Outer;
  procedure Nested(F: file);
  begin
  end;
var
  R: TR2;
  V: TV;
  W: TR3;
begin
  V := P1;
  W := procedure(F:
    Text)
    begin
    end;
  R := function:
    Text
    var
      I: Integer;
    begin
    end;
end;

var
  T: Text;
  I: Integer;

begin
  P1(T);
  P1(5);
  P2(T, T, T);
  I := F1;
end.
