program DynamicArrayUndeclaredElement;
{ A bracketed list given to a dynamic array whose elements hold a name no scope declares, as dcc64 37.0 reports it:
  the name's E2003, then E2026 at the token after the list where the array's elements are numbers (integers, Int64,
  Double, Currency), the name in an expression too, an inner list's once after the outer list; nothing more where they
  are characters, Booleans, an enumeration, strings or objects, nor after an element's other error (E2008, E2015). The
  token after a list stands more than 10 columns after the name, so that dcc64's flood control leaves none out
  (TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of a Variant's Constant", its probes). Written for these
  checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TE = (eA, eB);

const
  K = 3;

  A1: TArray<Integer> = [Lost1              ];

  A2: TArray<Byte> = [Lost2              ];

  A3: TArray<Int64> = [Lost3              ];

  A4: TArray<Double> = [Lost4              ];

  A5: TArray<Currency> = [Lost5              ];

  A6: TArray<Integer> = [Lost6 + 1              ];

  A7: TArray<Integer> = [Abs(Lost7)              ];

  A8: TArray<Integer> = [-Lost8              ];

  A9: TArray<Integer> = [K, Lost9              ];

  A10: TArray<Integer> = [Lost10(1)              ];

  A11: TArray<Integer> = [1] + [Lost11              ];

  A12: TArray<TArray<Integer>> = [
    [Lost12
    ],
    [1]
    ];

  A13: TArray<Integer> = [
    1,
    Lost13,
    2
    ];

  A14: array[0..0] of TArray<Integer> = ([Lost14             ]);

  B1: TArray<Char> = [Lost15              ];

  B2: TArray<Boolean> = [Lost16              ];

  B3: TArray<TE> = [Lost17              ];

  B4: TArray<string> = [Lost18 + 'a'              ];

  B5: TArray<TObject> = [Lost19              ];

  B6: TArray<Integer> = [1, 2 + 'b'              ];

  B7: TArray<Integer> = [nil + 1              ];

var
  G1: TArray<Integer> = [Lost20              ];

begin
end.
