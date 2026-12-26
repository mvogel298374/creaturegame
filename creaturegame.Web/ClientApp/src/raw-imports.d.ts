// Vite `?raw` imports: a file as a string, for the source-scanning tests.
declare module '*?raw' {
  const source: string;
  export default source;
}
