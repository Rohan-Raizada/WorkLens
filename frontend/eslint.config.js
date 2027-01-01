import js from '@eslint/js';
import prettier from 'eslint-config-prettier';
import jsxA11y from 'eslint-plugin-jsx-a11y';
import react from 'eslint-plugin-react';
import reactHooks from 'eslint-plugin-react-hooks';
import testingLibrary from 'eslint-plugin-testing-library';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  { ignores: ['dist', 'coverage', 'node_modules'] },
  js.configs.recommended,
  ...tseslint.configs.strictTypeChecked,
  ...tseslint.configs.stylisticTypeChecked,
  react.configs.flat['recommended'],
  react.configs.flat['jsx-runtime'],
  jsxA11y.flatConfigs.recommended,
  reactHooks.configs.flat['recommended-latest'],
  {
    languageOptions: {
      globals: { ...globals.browser },
      parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname },
    },
    settings: { react: { version: 'detect' } },
    rules: {
      'react-hooks/exhaustive-deps': 'error',
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/consistent-type-imports': 'error',
      '@typescript-eslint/explicit-function-return-type': ['error', { allowExpressions: true }],
      'max-lines-per-function': ['error', { max: 30, skipBlankLines: true, skipComments: true }],
      'max-params': ['error', 3],
      complexity: ['error', 10],
      'no-console': 'error',
      eqeqeq: 'error',
      // Rule zero: no role-name comparisons, no raw fetch outside the API client.
      'no-restricted-syntax': [
        'error',
        {
          selector: "BinaryExpression[left.property.name='role']",
          message: 'Never compare role names; use can("permission.code").',
        },
        {
          selector: "CallExpression[callee.name='fetch']",
          message: 'Use the shared apiClient, never raw fetch.',
        },
      ],
    },
  },
  {
    files: ['**/*.test.{ts,tsx}'],
    ...testingLibrary.configs['flat/react'],
    rules: { ...testingLibrary.configs['flat/react'].rules, 'max-lines-per-function': 'off' },
  },
  // The one place raw fetch is allowed.
  { files: ['src/shared/api/apiClient.ts'], rules: { 'no-restricted-syntax': 'off' } },
  { files: ['*.config.{js,ts}'], ...tseslint.configs.disableTypeChecked },
  prettier,
);
