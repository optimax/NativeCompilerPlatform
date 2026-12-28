unit GenericStartsGen;
{ GenericStartOrder's generic types (TO-DO-PAS "Native Pascal: Generic Types' Instances Started in dcc64's Order"): a generic
  record and a generic class, each with a class constructor and a class destructor that write their type argument's size,
  and the arrays of 1 to 32 bytes the program gives them, each instance told by its size. }

interface

type
  TR<T> = record
    A: T;
    class constructor Create;
    class destructor Destroy;
    class procedure Hello; static;
  end;

  TC<T> = class
    class constructor Create;
    class destructor Destroy;
    class procedure Hello;
  end;

  T1 = array[0..0] of Byte;
  T2 = array[0..1] of Byte;
  T3 = array[0..2] of Byte;
  T4 = array[0..3] of Byte;
  T5 = array[0..4] of Byte;
  T6 = array[0..5] of Byte;
  T7 = array[0..6] of Byte;
  T8 = array[0..7] of Byte;
  T9 = array[0..8] of Byte;
  T10 = array[0..9] of Byte;
  T11 = array[0..10] of Byte;
  T12 = array[0..11] of Byte;
  T13 = array[0..12] of Byte;
  T14 = array[0..13] of Byte;
  T15 = array[0..14] of Byte;
  T16 = array[0..15] of Byte;
  T17 = array[0..16] of Byte;
  T18 = array[0..17] of Byte;
  T19 = array[0..18] of Byte;
  T20 = array[0..19] of Byte;
  T21 = array[0..20] of Byte;
  T22 = array[0..21] of Byte;
  T23 = array[0..22] of Byte;
  T24 = array[0..23] of Byte;
  T25 = array[0..24] of Byte;
  T26 = array[0..25] of Byte;
  T27 = array[0..26] of Byte;
  T28 = array[0..27] of Byte;
  T29 = array[0..28] of Byte;
  T30 = array[0..29] of Byte;
  T31 = array[0..30] of Byte;
  T32 = array[0..31] of Byte;

implementation

class constructor TR<T>.Create;
begin
  WriteLn('R start ', SizeOf(T));
end;

class destructor TR<T>.Destroy;
begin
  WriteLn('R end ', SizeOf(T));
end;

class procedure TR<T>.Hello;
begin
  WriteLn('R hello ', SizeOf(T));
end;

class constructor TC<T>.Create;
begin
  WriteLn('C start ', SizeOf(T));
end;

class destructor TC<T>.Destroy;
begin
  WriteLn('C end ', SizeOf(T));
end;

class procedure TC<T>.Hello;
begin
  WriteLn('C hello ', SizeOf(T));
end;

end.
