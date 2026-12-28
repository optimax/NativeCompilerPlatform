unit Corpus.Constants platform;
{ Constants, typed constants, variables, hints, and the conditionals that test them (TO-DO-PAS "Aster: The Parser").
  Written for these checks. }

interface

type
  TPoint = record
    X, Y: Integer;
  end;
  TLine = record
    A, B: TPoint;
  end;
  TDay = (Mon, Tue, Wed, Thu, Fri, Sat, Sun);

const
  Version = 3;
  Next = Version + 1;
  Name = 'Corpus';
  Pi2 = 2 * 3.14159;
  Days = [Mon..Fri];
  Origin: TPoint = (X: 0; Y: 0);
  Diagonal: TLine = (A: (X: 0; Y: 0); B: (X: 1; Y: 1));
  Primes: array[0..4] of Integer = (2, 3, 5, 7, 11);
  Grid: array[0..1, 0..1] of Byte = ((1, 2), (3, 4));
  Corners: array[0..1] of TPoint = ((X: 0; Y: 0), (X: 9; Y: 9));
  Names: array of string = ['a', 'b'];
  DayNames: array[TDay] of string = ('Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun');
  Single: array[0..0] of Integer = (42);
  Computed = (Version + 1) * 2;
  Old = 1 deprecated 'Use Version';
  Legacy = 2 platform;
  Trial = 3 experimental;
  Lib = 4 library;

{$IF Next > 3}
const
  Supported = True;
{$ELSE}
  this text is left out
{$IFEND}

resourcestring
  SHello = 'Hello';
  SBye = 'Bye';

var
  Counter: Integer = 0;
  Start: TPoint = (X: 1; Y: 2);
  Alias: Integer absolute Counter;
  Shared: string deprecated;

threadvar
  PerThread: Integer;

implementation

{$IF Declared(Supported) and Supported and (Computed = 8)}
var
  Initialized: Boolean;
{$ELSE}
  this text is left out too
{$IFEND}

initialization
  Initialized := True;
  Counter := Version;
finalization
  Counter := 0;
end.
