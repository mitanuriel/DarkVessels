import { readFileSync, writeFileSync } from "node:fs";
import { isAbsolute, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

const [reportPath] = process.argv.slice(2);

if (!reportPath) {
    throw new Error("An LCOV report path is required.");
}

const absoluteReportPath = resolve(reportPath);
const repositoryRoot = resolve(fileURLToPath(new URL("../..", import.meta.url)));
const report = readFileSync(absoluteReportPath, "utf8");
const normalisedReport = report.replace(/^SF:(.+)$/gmu, (_, sourcePath) => {
    const absoluteSourcePath = isAbsolute(sourcePath)
        ? sourcePath
        : resolve(repositoryRoot, sourcePath);

    return `SF:${absoluteSourcePath.split(sep).join("/")}`;
});

writeFileSync(absoluteReportPath, normalisedReport);
