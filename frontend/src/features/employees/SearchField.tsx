import { TextField } from '@mui/material';
import { useEffect, useState } from 'react';
import { ProfileMessages } from '@/shared/constants/profileMessages';

const WAIT_MS = 300;
const MIN_LENGTH = 2;

function useDebouncedSearch(text: string, value: string, onSearch: (value: string) => void): void {
  useEffect(() => {
    const next = text.trim().length < MIN_LENGTH ? '' : text.trim();
    if (next === value) return undefined;
    const timer = setTimeout(() => {
      onSearch(next);
    }, WAIT_MS);
    return () => {
      clearTimeout(timer);
    };
  }, [text, value, onSearch]);
}

/** Searches once typing pauses; a single letter is not sent. */
export function SearchField(props: {
  value: string;
  onSearch: (value: string) => void;
}): React.JSX.Element {
  const { value, onSearch } = props;
  const [text, setText] = useState(value);
  const [seen, setSeen] = useState(value);
  if (seen !== value) {
    setSeen(value);
    setText(value);
  }
  useDebouncedSearch(text, value, onSearch);
  return (
    <TextField
      size="small"
      label={ProfileMessages.search}
      helperText={ProfileMessages.searchHelp}
      value={text}
      onChange={(event) => {
        setText(event.target.value);
      }}
    />
  );
}
