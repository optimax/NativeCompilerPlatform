program MethodResults;

{$APPTYPE CONSOLE}

{ A function's name assigned as its Result, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Method's Name Assigned as
  Its Result"): in a method's body (TCanvas.GetPixel's GetPixel := … of Vcl.Graphics, beside a unit's routine of its
  name called qualified), a class method's, a static class method's and a record method's; in a nested routine, the
  name of a function around it, out to the innermost of its name, which the nested routines share (a string result
  too); a recursive call of the function's name read. The output is dcc64's. }

uses MethodResultsPix;

type
  TCanvas = class
    function GetPixel(X, Y: Integer): Integer;
    function Plain: Integer;
    class function Make(N: Integer): Integer;
    class function Twice: Integer; static;
    function Describe(Wide: Boolean): string;
  end;

  TPoint2 = record
    X: Integer;
    function Sum(Y: Integer): Integer;
  end;

function TCanvas.GetPixel(X, Y: Integer): Integer;
begin
  GetPixel := MethodResultsPix.GetPixel(X, Y) + 1;
end;

function TCanvas.Plain: Integer;
begin
  Plain := 11;
end;

class function TCanvas.Make(N: Integer): Integer;
begin
  Make := N * 3;
end;

class function TCanvas.Twice: Integer;
begin
  Twice := 22;
end;

function TCanvas.Describe(Wide: Boolean): string;

  procedure Put(const S: string);
  begin
    Describe := S + '!';
  end;

begin
  Describe := 'narrow';
  if Wide then
    Put('wide');
end;

function TPoint2.Sum(Y: Integer): Integer;
begin
  Sum := X + Y;
end;

function Outer(N: Integer): Integer;

  function Inner(M: Integer): Integer;
  begin
    Inner := M * 2;
  end;

  procedure SetOuter;

    procedure Deeper;
    begin
      Outer := N + 1000;
    end;

  begin
    Outer := N + 100;
    if N > 5 then
      Deeper;
  end;

begin
  Outer := Inner(N);
  if N > 3 then
    SetOuter;
end;

function Joined(const A, B: string): string;

  procedure Join;
  begin
    Joined := A + '-' + B;
  end;

begin
  Joined := A;
  if B <> '' then
    Join;
end;

function GetPixel2(X: Integer): Integer;
begin
  GetPixel2 := X;
  if X > 0 then
    GetPixel2 := X + GetPixel2(X - 1);
end;

var
  C: TCanvas;
  P: TPoint2;
begin
  C := TCanvas.Create;
  Writeln(C.GetPixel(4, 2), ' ', C.Plain, ' ', TCanvas.Make(5), ' ', TCanvas.Twice);
  Writeln(C.Describe(False), ' ', C.Describe(True));
  P.X := 7;
  Writeln(P.Sum(3), ' ', Outer(2), ' ', Outer(4), ' ', Outer(6), ' ', GetPixel2(3));
  Writeln(Joined('a', ''), ' ', Joined('a', 'b'));
  C.Free;
end.

(* Output:
43 11 15 22
narrow wide!
10 4 104 1006 6
a a-b
*)
