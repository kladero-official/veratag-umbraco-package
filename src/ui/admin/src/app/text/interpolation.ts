export function splitText(template: string, marker: string): readonly [string, string] {
  const parts = template.split(`{${marker}}`)
  const [before, after] = parts
  if (parts.length !== 2 || before === undefined || after === undefined) {
    throw new Error(`Missing or duplicate UI text placeholder: ${marker}`)
  }
  return [before, after]
}
