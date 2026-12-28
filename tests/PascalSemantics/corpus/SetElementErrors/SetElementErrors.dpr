program SetElementErrors;

{ A set constructor's constant elements beyond 0 to 255 (TO-DO-PAS "Native Pascal: A for-in Set's Inline Variable and
  Its Elements Beyond 255"), as dcc64 37.0 reports them, each such element: W1012 and E1012 for a value or a low bound
  outside 0 to 255 and for a high bound below 0 or above 256, W1012 alone for a high bound of 256, nothing for a range
  whose low bound exceeds its high bound within them. dcc64 warns twice of the program's first such element where it is
  a for-in loop's, which this test avoids by an assignment first, and gives H2135 for a loop over a set its errors left
  empty, a hint npas gives nowhere. }

{$APPTYPE CONSOLE}

var
  S: set of Byte;
  I: Integer;
  B: Byte;

begin
  S := [1, 700];
  S := [256];
  S := [-1];
  S := [300..2];
  S := [5..-1];
  S := [0..257];
  S := [255..256];
  S := [5..3];
  for I in [1, 300..302] do Write(I);
  for I in [300..301, 400..401] do Write(I);
  for I in [300, 1..2, 400] do Write(I);
  for B in [1..2, 300] do Write(B);
  for I in [-1..0] do Write(I);
  for I in [1, 255..256] do Write(I);
  for var X in [1, 300..302] do Write(X);
end.
