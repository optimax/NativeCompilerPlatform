program CaseLabelsCut;

{ Case labels beyond an integer selector's type, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: W1012 for Case Labels
  Beyond the Selector's Type"): each warned of (W1012) and cut to the selector's type, its size and sign, so that a Byte's
  300 matches 44, its -1 255, a ShortInt's 200 -56, a Word's 70000 4464, an Integer's 3000000000 -1294967296 and a
  Cardinal's -1 4294967295, a range's bounds too. }

{$APPTYPE CONSOLE}

type
  TR = 1..10;

procedure Bytes(B: Byte);
begin
  case B of
    300: Writeln(B, ' is 300');
    -1: Writeln(B, ' is -1');
    -10..-5: Writeln(B, ' is in -10..-5');
  else
    Writeln(B, ' matches none');
  end;
end;

procedure ShortInts(S: ShortInt);
begin
  case S of
    200: Writeln(S, ' is 200');
    128..130: Writeln(S, ' is in 128..130');
  else
    Writeln(S, ' matches none');
  end;
end;

procedure Words(W: Word);
begin
  case W of
    70000: Writeln(W, ' is 70000');
    -2: Writeln(W, ' is -2');
  else
    Writeln(W, ' matches none');
  end;
end;

procedure Integers(I: Integer);
begin
  case I of
    3000000000: Writeln(I, ' is 3000000000');
    4294967295: Writeln(I, ' is 4294967295');
  else
    Writeln(I, ' matches none');
  end;
end;

procedure Cardinals(C: Cardinal);
begin
  case C of
    -1: Writeln(C, ' is -1');
    -3..-2: Writeln(C, ' is in -3..-2');
  else
    Writeln(C, ' matches none');
  end;
end;

procedure Subranges(R: TR);
begin
  case R of
    0: Writeln(R, ' is 0');
    11..12: Writeln(R, ' is in 11..12');
  else
    Writeln(R, ' matches none');
  end;
end;

begin
  Bytes(44); Bytes(255); Bytes(250); Bytes(246); Bytes(5);
  ShortInts(-56); ShortInts(-128); ShortInts(-126); ShortInts(127);
  Words(4464); Words(65534); Words(7);
  Integers(-1294967296); Integers(-1); Integers(3);
  Cardinals(4294967295); Cardinals(4294967293); Cardinals(1);
  Subranges(TR(0)); Subranges(TR(11)); Subranges(5);
end.
(* Output:
44 is 300
255 is -1
250 is in -10..-5
246 is in -10..-5
5 matches none
-56 is 200
-128 is in 128..130
-126 is in 128..130
127 matches none
4464 is 70000
65534 is -2
7 matches none
-1294967296 is 3000000000
-1 is 4294967295
3 matches none
4294967295 is -1
4294967293 is in -3..-2
1 matches none
0 is 0
11 is in 11..12
5 matches none
*)
