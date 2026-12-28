program StringConstantCharArrayErrors;

{ A string or a character constant given to an array of characters, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal:
  A String Constant Assigned to an Array of Char"): an array whose index starts at 0 takes one of no more characters than
  its elements, another one of as many characters as its elements; E2010 naming the array's type and the constant's for
  any other, assigned, given to a parameter, and as a typed constant's value, where E2072 is not given; a string
  variable and another array type E2010 too. }

{$APPTYPE CONSOLE}

type
  TC5 = array[0..4] of Char;
  TC5b = array[1..5] of Char;
  TA5 = array[0..4] of AnsiChar;
  TA5b = array[1..5] of AnsiChar;
  TC5c = array[2..6] of Char;

const
  K1: TC5 = 'abcdef';
  K2: TC5b = 'abcd';
  K3: TC5b = 'abcdef';
  K4: TA5 = 'abcdefg';
  K5: TC5 = '';
  K6: TC5 = 'a';
  K7: array[0..2, 0..3] of Char = ('ab', 'cde', 'f');
  K8: array[1..2, 0..3] of AnsiChar = ('ab', 'cdefg');

var
  S: string;
  C5: TC5;
  C5b: TC5b;
  A5: TA5;
  A5b: TA5b;
  C5c: TC5c;

procedure TakeC5b(const X: TC5b);
begin
end;

begin
  C5 := 'abcd';
  C5 := 'abcdef';
  C5b := 'abcde';
  C5b := 'abcd';
  C5b := 'abcdef';
  A5 := 'abc';
  A5b := 'abcd';
  C5c := 'abcde';
  C5c := 'abcd';
  S := 'abc';
  C5 := S;
  TakeC5b('abcd');
  TakeC5b('abcde');
  C5b := C5;
end.
