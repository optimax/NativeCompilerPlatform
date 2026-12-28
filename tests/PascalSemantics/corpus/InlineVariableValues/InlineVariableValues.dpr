program InlineVariableValues;

{ An inline variable's value checked against its type as an assignment's (TO-DO-PAS "Native Pascal: Inline Variables'
  Initial Values Checked"), as dcc64 37.0 reports it: E2008 for a record given to a ShortString and an integer to one,
  E2010 naming the two types otherwise, a procedure's value too, W1012 for a constant beyond the type's bounds; a
  function's name its call's result; a bracketed list given to a dynamic array its elements. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
  end;
  TColor = (Red, Green);
  TColors = set of TColor;
  TSmall = 1..10;
  TInts = array of Integer;

procedure Q;
begin
end;

function F: Integer;
begin
  Result := 1;
end;

var
  R: TRec;
  O: TObject;
begin
  var X: ShortString := R;
  var K: Integer := 'a';
  var S: string := 5;
  var D: Double := 'x';
  var I2: Integer := 1.5;
  var B: Boolean := 1;
  var C: TColor := 1;
  var Sm: TSmall := 20;
  var By: Byte := 300;
  var P: Pointer := 5;
  var Rec: TRec := 5;
  var Ob: TObject := R;
  var Pr: Integer := Q;
  var Fn: string := F;
  var Ch: Char := 'ab';
  var SS: ShortString := 5;
  var Ok: Integer := F;
  var DA: TInts := [1, 2];
  var DB: TInts := ['x'];
  var Cs: TColors := [Red];
  var Cs2: TColors := [1];
  var Inferred := R;
  WriteLn(X, K, S, D, I2, B, Ord(C), Sm, By, Rec.X, Ok, Length(DA), Inferred.X);
end.
