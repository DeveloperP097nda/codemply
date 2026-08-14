export const acceptedResumeTypes = '.pdf,.docx,.txt,.md,.markdown'

export const maxResumeBytes = 8 * 1024 * 1024

export class ResumeFileError extends Error {}

function extensionOf(name: string) {
  const dot = name.lastIndexOf('.')

  return dot < 0 ? '' : name.slice(dot).toLowerCase()
}

async function readPlainText(file: File) {
  return (await file.text()).trim()
}

async function readPdf(file: File) {
  const pdfjs = await import('pdfjs-dist')
  const worker = await import('pdfjs-dist/build/pdf.worker.min.mjs?url')

  pdfjs.GlobalWorkerOptions.workerSrc = worker.default

  const document = await pdfjs.getDocument({ data: await file.arrayBuffer() }).promise

  const pages: string[] = []

  for (let page = 1; page <= document.numPages; page += 1) {
    const content = await (await document.getPage(page)).getTextContent()

    pages.push(
      content.items
        .map((item) => ('str' in item ? item.str : ''))
        .join(' ')
        .replace(/\s+/g, ' ')
        .trim(),
    )
  }

  document.cleanup()

  return pages.filter(Boolean).join('\n\n').trim()
}

async function readDocx(file: File) {
  const mammoth = await import('mammoth/mammoth.browser')

  const result = await mammoth.extractRawText({ arrayBuffer: await file.arrayBuffer() })

  return result.value.trim()
}

export async function extractResumeText(file: File) {
  if (file.size > maxResumeBytes) {
    throw new ResumeFileError('That file is larger than 8 MB.')
  }

  const extension = extensionOf(file.name)

  let text: string

  try {
    if (extension === '.pdf') text = await readPdf(file)
    else if (extension === '.docx') text = await readDocx(file)
    else if (['.txt', '.md', '.markdown'].includes(extension)) text = await readPlainText(file)
    else if (file.type.startsWith('text/')) text = await readPlainText(file)
    else {
      throw new ResumeFileError(
        extension === '.doc'
          ? 'Old .doc files are not supported. Save it as .docx or PDF first.'
          : 'Use a PDF, DOCX, or plain text file.',
      )
    }
  } catch (error) {
    if (error instanceof ResumeFileError) throw error

    throw new ResumeFileError('That file could not be read. Try exporting it again as a PDF.')
  }

  if (text.length < 100) {
    throw new ResumeFileError(
      'Not much text came out of that. If it is a scanned PDF, the text is an image — paste it instead.',
    )
  }

  return text
}
