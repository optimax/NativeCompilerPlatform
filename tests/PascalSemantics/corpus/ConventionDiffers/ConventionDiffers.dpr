program ConventionDiffers;

{$APPTYPE CONSOLE}

// Declarations of one key that differ in their calling convention, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
// E2037 for Two Declarations of One Key Differing Only in Calling Convention"): a forward declaration, or an
// implementation, that names a convention other than the earlier declaration's (register where that names none, winapi
// as stdcall) is E2037 where the convention is read, a forward one then E2004 at its forward directive, left out within
// 10 columns of the convention; one that names none takes the declaration's. A forward declaration repeating one that
// waits for its body waits with it: E2065 at its own forward directive where no implementation comes, none where one
// does. A repeated forward's heading of other names or default values is E2037 too, as an implementation's would be, and
// both E2037s where the heading and the convention differ. Methods' implementations (a class's, a record's) alike. Two
// bodies of one key are E2004 alone. dcc64's lines. Written for these checks.

type
  TC = class
    procedure M1;
    procedure M2; stdcall;
    class procedure M3;
    function F4: Integer; stdcall;
    procedure M5(X: Integer);
  end;
  TR = record
    procedure N1;
    class procedure N2; static;
  end;

procedure P1(X: Integer); forward;
procedure P1(X: Integer); stdcall; forward;
procedure P1(X: Integer);
begin
end;

procedure P2(X: Integer); forward;
procedure P2(X: Integer); stdcall;          forward;
procedure P2(X: Integer); stdcall;
begin
end;

procedure P3(X: Integer); stdcall; forward;
procedure P3(X: Integer); cdecl; forward;
procedure P3(X: Integer); pascal; forward;

procedure P4(X: Integer); stdcall; forward;
procedure P4(X: Integer); forward;
procedure P5; stdcall; forward;
procedure P5; winapi; forward;
procedure P6; forward;
procedure P6; register; forward;
procedure P7; stdcall; forward;
procedure P7; register; forward;

procedure P8(X: Integer); overload; forward;
procedure P8(X: Integer); stdcall; overload; forward;
procedure P8(X: Integer); overload; stdcall; forward;
procedure P8(X: Integer);
begin
end;

procedure P9(X: Integer); forward;
procedure P9(Y: Integer); forward;
procedure P9(X: Integer = 1); forward;
procedure P9(Y: Integer);                 stdcall;                    forward;
procedure P9(X: Integer);
begin
end;

procedure P10;
  forward;
procedure P10;
  stdcall; forward;

procedure Q1(X: Integer); forward;
procedure Q1(X: Integer); stdcall;
begin
end;

procedure Q2(X: Integer); stdcall; forward;
procedure Q2(X: Integer);
begin
end;

procedure Q3(X: Integer); stdcall; forward;
procedure Q3(X: Integer); cdecl;
begin
end;

function Q4(X: Integer): Integer; forward;
function Q4(X: Integer): Integer; safecall;
begin
  Result := X;
end;

procedure Q5(X: Integer); forward;
procedure Q5(Y: Integer);                 stdcall;
begin
end;

procedure Q6; forward;
procedure Q6; stdcall; external 'kernel32.dll' name 'GetTickCount';

procedure Q7;
begin
end;
procedure Q7; stdcall;
begin
end;

procedure TC.M1; stdcall;
begin
end;

procedure TC.M2;
begin
end;

class procedure TC.M3; cdecl;
begin
end;

function TC.F4: Integer; register;
begin
  Result := 0;
end;

procedure TC.M5(Y: Integer);                   stdcall;
begin
end;

procedure TR.N1; stdcall;
begin
end;

class procedure TR.N2; stdcall;
begin
end;

begin
end.
