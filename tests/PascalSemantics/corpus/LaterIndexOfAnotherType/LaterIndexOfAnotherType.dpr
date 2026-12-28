program LaterIndexOfAnotherType;

{ An index of another type than its dimension's in a later dimension, of a multi-dimensional array and of an array of
  arrays, is E2010 as the first dimension's is, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: Statement Words Read
  as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes): constants and
  variables of a character, a Boolean, an enumeration, a real and a string type; a second on the same line left out by
  dcc64's rule for errors close together, on the next line reported. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (EA, EB, EC);

var
  I: Integer; C: Char; B: Boolean;
  M: array[0..9, 0..9] of Integer;
  N: array[0..9] of array[0..9] of Integer;
  K: array[0..200, 0..200] of Integer;
  ME: array[TE, 0..9] of Integer;

begin
  I := M[1, 'x'];
  I := M['x', 'y'];
  I := M['x',
    'y'];
  I := N[1, 'x'];
  I := N[1]['x'];
  I := K[1, 'x'];
  I := M[I, C];
  I := M[I,
    C];
  I := ME[EA, B];
  I := ME[EA,
    EB];
  I := ME[1,
    2];
  M[1, 'x'] := I;
  I := M[1, 1.5];
  I := M[1, 'ab'];
end.
