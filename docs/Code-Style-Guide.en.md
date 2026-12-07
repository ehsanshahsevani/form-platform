# Permanent Coding Style Guide

This guide applies to new and existing FormPlatform source changes. Review it before changing code and check the final diff against it before finishing each task.

## Rules

1. **Avoid handwritten SQL whenever possible.** Use EF Core and its change tracker for data access. Raw SQL is allowed only when a clear technical need cannot be met through EF APIs; document why and note provider-specific behavior.
2. **Do not use expression-bodied syntax for methods or properties.** Write method bodies and getters with braces and clear statements. Lambdas required by APIs such as LINQ and EF Core are allowed because those APIs accept delegates or expressions. Prefer named, readable methods for endpoint handlers where practical.
3. **For readable negative conditions, write `condition == false` instead of `!condition`.** This rule does not apply to the comparison operator `!=`.
4. **Keep each primary type in its own file.** Related DTOs or models that form one contract may share a file. A DbContext, EF configurations, and each Repository must have separate files. Do not group classes just because they live in the same area; there must be a clear conceptual relationship.
5. **In EF Core filters, put each independent condition in its own `Where`.** Do not combine independent filter conditions with `&&` in one `Where`. For example:

   ```csharp
   query
       .Where(item => item.TenantId == tenantId)
       .Where(item => item.FormId == formId);
   ```

6. **Put each independent statement or action on its own line.** Do not chain calls, assignments, or assertions on one semicolon-separated line. Format multi-part conditions and data across clear lines.
7. **Use whitespace and line breaks to show code structure.** Use tabs for indentation in C# to match the project's current files. Do not leave trailing whitespace or add repeated spaces to align text.
8. **Separate logical blocks with one blank line.** Separate class members, independent steps in a method, and the end of one control-flow block from the next. Do not put blank lines inside a multiline call or condition.
9. **Wrap long calls for readability.** When an argument list is hard to read on one line, put the opening parenthesis on the call line, each argument on its own equally indented line, and the closing parenthesis with the call. Indent each nested call one additional level.
10. **Wrap multiline expressions consistently after the assignment or operator.** For a long assignment, put the right-hand expression on the next line with one additional indentation level. Do not split an expression into unrelated pieces or insert blank lines within it.
11. **Keep control-flow bodies visually distinct.** Put braces on separate lines even for short bodies; put each statement inside on its own line. Add a blank line after the block when a new logical step follows.

Expected formatting for nested calls and multiline arguments:

```csharp
errors.Add(
	ConfigurationError(
		FieldErrorCodes.ConfigTypeInvalid,
		$"options[{optionIndex}]",
		"Each option must be an object."));
```

Expected multiline expression and separation of logical steps:

```csharp
var allowedValues =
	ReadOptionValues(configuration);

if (multiple == true)
{
	ValidateMultipleValue(
		value,
		required,
		allowedValues,
		errors);

	return errors;
}
```

## Exceptions and scope

- Do not hand-format EF Core migration files or other generated artifacts. Update them with their generating tools when needed.
- The `Where` rule applies to EF Core predicates; use the same readable style for simple in-memory LINQ filters too.
- The expression-bodied syntax rule does not prohibit lambdas required by EF/LINQ. Ordinary methods and getters must use block bodies.
- The current `DropdownFieldTypeDefinition.cs` formatting is a reference for wrapping long lines and spacing logical blocks. Preserve user changes to that sample file; this guide describes the rule and does not authorize rewriting the sample.
